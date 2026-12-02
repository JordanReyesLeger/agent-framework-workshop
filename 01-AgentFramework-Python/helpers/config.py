"""Configuración compartida del workshop.

Carga las credenciales de Azure OpenAI desde:
1. `appsettings.Development.json` (si existe, ignorado por git)
2. `appsettings.json` (valores por defecto / placeholders)
3. Variables de entorno (sobrescriben los anteriores)

Soporta dos modos de autenticación (mismo patrón que el proyecto AF-WebChat):
- **API key**: si `AZURE_OPENAI_API_KEY` (o `AzureOpenAI.ApiKey`) está definido
- **AzureCliCredential**: si no hay API key, usa `az login` (recomendado para dev)

Expone una única función pública: `create_chat_client()` que devuelve un
`OpenAIChatClient` listo para pasar al constructor de `Agent(...)`.
"""

from __future__ import annotations

import json
import os
from functools import lru_cache
from pathlib import Path
from typing import Any

_BASE_DIR = Path(__file__).resolve().parent.parent

try:
    from dotenv import load_dotenv

    load_dotenv(_BASE_DIR / ".env")
except ImportError:  # pragma: no cover
    pass

from agent_framework.openai import OpenAIChatClient, OpenAIChatCompletionClient


@lru_cache(maxsize=1)
def _load_settings() -> dict[str, Any]:
    """Carga `appsettings.json` y, si existe, lo sobreescribe con `appsettings.Development.json`."""
    settings: dict[str, Any] = {}

    base_file = _BASE_DIR / "appsettings.json"
    dev_file = _BASE_DIR / "appsettings.Development.json"

    if base_file.exists():
        settings.update(json.loads(base_file.read_text(encoding="utf-8")))

    if dev_file.exists():
        dev = json.loads(dev_file.read_text(encoding="utf-8"))
        # Merge superficial por sección
        for k, v in dev.items():
            if isinstance(v, dict) and isinstance(settings.get(k), dict):
                settings[k].update(v)
            else:
                settings[k] = v

    return settings


def _get(key: str, env_var: str | None = None, default: str | None = None) -> str:
    """Devuelve `AzureOpenAI:<key>` de settings, o la variable de entorno, o default. Falla si no hay valor."""
    value = _get_optional(key, env_var, default)
    if not value:
        raise RuntimeError(
            f"Falta la configuración 'AzureOpenAI.{key}'. "
            f"Defínela en .env, appsettings.Development.json o en la variable de entorno {env_var}."
        )
    return value


def _get_optional(key: str, env_var: str | None = None, default: str | None = None) -> str | None:
    """Como `_get` pero retorna `None` en lugar de fallar si no hay valor."""
    settings = _load_settings().get("AzureOpenAI", {})
    return settings.get(key) or (os.getenv(env_var) if env_var else None) or default


# ---------- API pública ----------


def get_endpoint() -> str:
    return _get("Endpoint", "AZURE_OPENAI_ENDPOINT")


def get_api_key() -> str | None:
    """API key opcional. Si está definida, tanto los modelos como el proyecto de Foundry
    usan esta llave sin requerir `az login` ni acceso RBAC a la suscripción.
    Si no está definida, se usa `DefaultAzureCredential`."""
    return (
        _get_optional("ApiKey", "AZURE_OPENAI_API_KEY")
        or os.getenv("FOUNDRY_API_KEY")
        or None
    )


def get_deployment_name() -> str:
    # Soporta tanto `DeploymentName` (workshop) como `ChatDeployment` (proyecto AF-WebChat)
    settings = _load_settings().get("AzureOpenAI", {})
    value = (
        settings.get("DeploymentName")
        or settings.get("ChatDeployment")
        or os.getenv("AZURE_OPENAI_MODEL")
        or os.getenv("AZURE_OPENAI_DEPLOYMENT")
    )
    if not value:
        raise RuntimeError(
            "Falta la configuración del deployment de Azure OpenAI. "
            "Defínela en .env (AZURE_OPENAI_MODEL) o en appsettings.Development.json."
        )
    return value


def get_api_version() -> str:
    return _get("ApiVersion", "AZURE_OPENAI_API_VERSION", default="2025-03-01-preview")


def create_chat_client() -> OpenAIChatClient:
    """Crea un `OpenAIChatClient` apuntando a tu recurso Azure OpenAI.

    Auth automática:
    - Si hay `AZURE_OPENAI_API_KEY` (o `AzureOpenAI.ApiKey` en settings) → usa API key.
    - Si no → usa `AzureCliCredential` (requiere `az login` previamente).

    Úsalo así desde un notebook::

        from agent_framework import Agent
        from helpers.config import create_chat_client

        agent = Agent(
            client=create_chat_client(),
            instructions="...",
            name="...",
        )
    """
    endpoint = get_endpoint().rstrip("/")
    # La v1 API requiere dominio .openai.azure.com (no .cognitiveservices.azure.com)
    endpoint = endpoint.replace(".cognitiveservices.azure.com", ".openai.azure.com")
    base_url = f"{endpoint}/openai/v1/"
    api_key = get_api_key()

    if api_key:
        return OpenAIChatClient(
            model=get_deployment_name(),
            api_key=api_key,
            base_url=base_url,
        )

    # Sin API key → DefaultAzureCredential asíncrono (requiere `az login`)
    try:
        from azure.identity.aio import DefaultAzureCredential, get_bearer_token_provider
    except ImportError as e:  # pragma: no cover
        raise RuntimeError(
            "No hay AZURE_OPENAI_API_KEY definido y `azure-identity` no está instalado. "
            "Ejecuta: pip install azure-identity"
        ) from e

    token_provider = get_bearer_token_provider(
        DefaultAzureCredential(), "https://cognitiveservices.azure.com/.default"
    )

    return OpenAIChatClient(
        model=get_deployment_name(),
        api_key=token_provider,
        base_url=base_url,
    )


def create_chat_completions_client() -> OpenAIChatCompletionClient:
    """Crea un `OpenAIChatCompletionClient` clásico basado en la API de **Chat Completions**
    (`/openai/v1/chat/completions`), a diferencia de `create_chat_client()` que usa la
    **Responses API** (`/openai/v1/responses`).

    Útil en el Módulo 06 para comparar lado a lado:
    - **Chat Completions API**: stateless en el servidor (el cliente reenvía todo el historial local;
      no expone bloques de resumen de razonamiento `reasoning`).
    - **Responses API** (`create_chat_client()`): stateful opcional en el servidor (`previous_response_id` /
      `service_session_id`), caché automático de tokens y soporte de resumen de razonamiento (`gpt-5.4`).
    """
    endpoint = get_endpoint().rstrip("/")
    endpoint = endpoint.replace(".cognitiveservices.azure.com", ".openai.azure.com")
    base_url = f"{endpoint}/openai/v1/"
    api_key = get_api_key()

    if api_key:
        return OpenAIChatCompletionClient(
            model=get_deployment_name(),
            api_key=api_key,
            base_url=base_url,
        )

    from azure.identity.aio import DefaultAzureCredential, get_bearer_token_provider

    token_provider = get_bearer_token_provider(
        DefaultAzureCredential(), "https://cognitiveservices.azure.com/.default"
    )

    return OpenAIChatCompletionClient(
        model=get_deployment_name(),
        api_key=token_provider,
        base_url=base_url,
    )


# ---------- Foundry ----------

_ENSURED_LAB_AGENTS: dict[str, tuple[str, str]] = {}


class _StaticApiKeyCredential:
    """Credencial compatible con `AIProjectClient` / `FoundryChatClient` / `FoundryAgent`
    que permite autenticar contra el endpoint del proyecto de Microsoft Foundry usando
    únicamente una API Key (`AZURE_OPENAI_API_KEY` / `FOUNDRY_API_KEY`), sin requerir `az login`.
    """

    def __init__(self, api_key: str) -> None:
        self._api_key = api_key

    async def get_token(self, *scopes: str, **kwargs: Any):
        from azure.core.credentials import AccessToken

        return AccessToken(self._api_key, 9999999999)

    async def close(self) -> None:
        pass

    async def __aenter__(self):
        return self

    async def __aexit__(self, *args: Any) -> None:
        pass


def _get_foundry_credential():
    api_key = get_api_key()
    if api_key:
        return _StaticApiKeyCredential(api_key)
    from azure.identity.aio import DefaultAzureCredential

    return DefaultAzureCredential()


def _get_foundry_headers() -> dict[str, str] | None:
    api_key = get_api_key()
    return {"api-key": api_key} if api_key else None


def get_foundry_endpoint() -> str:
    """Endpoint del proyecto Foundry (FOUNDRY_PROJECT_ENDPOINT o AzureOpenAI:EndpointProject)."""
    value = _get_optional("EndpointProject", "FOUNDRY_PROJECT_ENDPOINT")
    if not value:
        raise RuntimeError(
            "Falta FOUNDRY_PROJECT_ENDPOINT (o AzureOpenAI.EndpointProject). "
            "Defínela en .env o como variable de entorno."
        )
    return value


def get_foundry_model() -> str:
    return os.getenv("FOUNDRY_MODEL") or get_deployment_name()


def get_foundry_agent_name() -> str:
    return _get_optional("FoundryAgentName", "FOUNDRY_AGENT_NAME", default="mi-agente-taller") or "mi-agente-taller"


def create_foundry_client():
    """Crea un `FoundryChatClient` apuntando a tu proyecto Foundry.

    Soporta tanto autenticación por API key (`AZURE_OPENAI_API_KEY` / `ApiKey` para asistentes
    sin acceso a la suscripción) como `DefaultAzureCredential` (`az login`).
    """
    from agent_framework.foundry import FoundryChatClient

    return FoundryChatClient(
        project_endpoint=get_foundry_endpoint(),
        model=get_foundry_model(),
        credential=_get_foundry_credential(),
        default_headers=_get_foundry_headers(),
    )


async def ensure_foundry_agent(
    agent_name: str,
    instructions: str,
    *,
    description: str | None = None,
    tools: list[Any] | None = None,
    handoff_targets: list[str] | None = None,
) -> tuple[str, str]:
    """Paso 1 (Gobernanza en Microsoft Foundry Agent Service):
    Asegura que el agente exista en el catálogo de Microsoft Foundry Agent Service
    con el modelo de razonamiento (`gpt-5.4` + `Reasoning(effort="low", summary="detailed")`).
    - Si se usa `DefaultAzureCredential` y ya existe con la misma definición, reutiliza la versión actual.
    - Si se usa `AZURE_OPENAI_API_KEY` (asistente sin acceso a la suscripción), referencia directamente
      el agente ya publicado en el proyecto de Foundry (`version="latest"`).
    Retorna `(agent_name, version)`.
    """
    from azure.ai.projects.aio import AIProjectClient
    from azure.ai.projects.models import FunctionTool as FoundryFunctionToolDef
    from azure.ai.projects.models import PromptAgentDefinition, Reasoning
    from azure.core.exceptions import ResourceNotFoundError

    foundry_tools: list[Any] = []
    tool_names: list[str] = []

    if tools:
        for t in tools:
            if hasattr(t, "name") and hasattr(t, "parameters") and callable(t.parameters):
                foundry_tools.append(
                    FoundryFunctionToolDef(
                        name=t.name,
                        description=getattr(t, "description", "") or "",
                        parameters=t.parameters(),
                        strict=False,
                    )
                )
                tool_names.append(t.name)
            else:
                foundry_tools.append(t)
                tool_names.append(getattr(t, "name", type(t).__name__))

    if handoff_targets:
        for target in handoff_targets:
            ho_name = f"handoff_to_{target}"
            if ho_name not in tool_names:
                foundry_tools.append(
                    FoundryFunctionToolDef(
                        name=ho_name,
                        description=f"Handoff to the {target} agent.",
                        parameters={"type": "object", "properties": {}},
                        strict=False,
                    )
                )
                tool_names.append(ho_name)

    model = get_foundry_model()
    signature = f"{model}|{description}|{instructions.strip()}|{','.join(sorted(tool_names))}"

    if agent_name in _ENSURED_LAB_AGENTS and _ENSURED_LAB_AGENTS[agent_name][0] == signature:
        return agent_name, _ENSURED_LAB_AGENTS[agent_name][1]

    # Modo ApiKey: los agentes del taller ya están publicados en el proyecto de Foundry
    if get_api_key():
        _ENSURED_LAB_AGENTS[agent_name] = (signature, "latest")
        return agent_name, "latest"

    credential = _get_foundry_credential()
    async with AIProjectClient(endpoint=get_foundry_endpoint(), credential=credential) as project:
        try:
            existing = await project.agents.get(agent_name=agent_name)
            latest = existing.versions.get("latest") if isinstance(existing.versions, dict) else getattr(existing.versions, "latest", None)
            if latest is not None:
                defn = getattr(latest, "definition", None)
                existing_instr = (getattr(defn, "instructions", "") or "").strip()
                existing_model = getattr(defn, "model", "") or ""
                existing_tools = getattr(defn, "tools", None) or []
                existing_tool_names = sorted(
                    getattr(et, "name", type(et).__name__) for et in existing_tools
                )
                if (
                    existing_model.lower() == model.lower()
                    and existing_instr == instructions.strip()
                    and existing_tool_names == sorted(tool_names)
                ):
                    ver_str = str(getattr(latest, "version", "1"))
                    _ENSURED_LAB_AGENTS[agent_name] = (signature, ver_str)
                    await credential.close()
                    return agent_name, ver_str
        except ResourceNotFoundError:
            pass

        created = await project.agents.create_version(
            agent_name=agent_name,
            description=description,
            definition=PromptAgentDefinition(
                model=model,
                instructions=instructions,
                reasoning=Reasoning(effort="low", summary="detailed"),
                tools=foundry_tools if foundry_tools else None,
            ),
        )
        ver_str = str(created.version)
        _ENSURED_LAB_AGENTS[agent_name] = (signature, ver_str)

    await credential.close()
    return agent_name, ver_str


async def get_existing_foundry_agent_details(agent_name: str) -> dict[str, str]:
    """Consulta un agente que YA existe en Microsoft Foundry Agent Service
    SIN crear una versión nueva. Retorna un dict con `name`, `id` y `version`.
    """
    if get_api_key():
        return {
            "name": agent_name,
            "id": agent_name,
            "version": "latest",
            "description": f"Agente gobernado {agent_name} en Foundry",
        }

    from azure.ai.projects.aio import AIProjectClient

    credential = _get_foundry_credential()
    async with AIProjectClient(endpoint=get_foundry_endpoint(), credential=credential) as project:
        details = await project.agents.get(agent_name=agent_name)
        latest = details.versions.get("latest") if isinstance(details.versions, dict) else getattr(details.versions, "latest", None)
        version = str(getattr(latest, "version", "1")) if latest else "1"
        description = getattr(latest, "description", None) if latest else None
        result = {
            "name": details.name,
            "id": details.id,
            "version": version,
            "description": description or "",
        }
    await credential.close()
    return result


async def get_existing_foundry_agent(
    agent_name: str,
    *,
    description: str | None = None,
    tools: list[Any] | None = None,
):
    """Paso 2 (Consumo gobernado sin recrear):
    Manda a llamar un agente YA existente en Microsoft Foundry Agent Service
    sin volverlo a crear. Soporta tanto autenticación por API Key (`AZURE_OPENAI_API_KEY`)
    como `DefaultAzureCredential` (`az login`).
    """
    from agent_framework import Agent, AgentSession
    from agent_framework.foundry import FoundryAgent
    from agent_framework_foundry._agent import _FoundryAgentChatClient

    class _GovernedFoundryAgentChatClient(_FoundryAgentChatClient):
        async def _prepare_options(self, messages, options, **kwargs):
            opts = dict(options) if options else {}
            opts.pop("response_format", None)
            run_options = await super()._prepare_options(messages, opts, **kwargs)
            run_options.pop("text", None)
            run_options.pop("text_format", None)
            return run_options

    class GovernedFoundryAgent(Agent):
        def __init__(self, *args, **kwargs):
            super().__init__(*args, **kwargs)
            self._default_session = AgentSession()

        def run(self, messages=None, *, stream: bool = False, session: AgentSession | None = None, **kwargs):
            effective_session = session if session is not None else (self._default_session if isinstance(messages, str) else None)
            if stream:
                return super().run(messages, stream=True, session=effective_session, **kwargs)

            async def _run_in_current_task():
                return await super(GovernedFoundryAgent, self).run(messages, stream=False, session=effective_session, **kwargs)

            return _run_in_current_task()

    info = await get_existing_foundry_agent_details(agent_name)
    resolved_description = description or info["description"] or f"Agente gobernado {agent_name} en Foundry"
    resolved_version = None if info["version"] == "latest" else info["version"]

    raw_foundry_agent = FoundryAgent(
        project_endpoint=get_foundry_endpoint(),
        agent_name=agent_name,
        agent_version=resolved_version,
        name=agent_name,
        description=resolved_description,
        credential=_get_foundry_credential(),
        default_headers=_get_foundry_headers(),
        tools=tools,
        client_type=_GovernedFoundryAgentChatClient,
        require_per_service_call_history_persistence=True,
    )

    return GovernedFoundryAgent(
        client=raw_foundry_agent.client,
        name=agent_name,
        description=resolved_description,
        tools=tools,
        require_per_service_call_history_persistence=True,
    )


