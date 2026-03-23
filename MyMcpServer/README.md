# MyMcpServer — one project, stdio + HTTP MCP

Single **.NET 10** app using the official **[C# MCP SDK](https://github.com/modelcontextprotocol/csharp-sdk)**.

| Mode | When | How |
|------|------|-----|
| **Stdio** (default) | Cursor, Claude Desktop | `dotnet run` or [`.cursor/mcp.json`](../.cursor/mcp.json) |
| **HTTP** | Cloud, **ChatApp** bridge | `dotnet run -- --http` or **`MCP_TRANSPORT=http`** |

**Tools** in **`Tools/`**:

- **`SampleTools` / `ExtraTools`** — demos.
- **`FilesystemTools`** — `list_directory`, `read_file` (paths under **`Filesystem:AllowedRoot`** in `appsettings.json`).

In **HTTP** mode, **ChatApp** calls **`POST /invoke`** with `{ "tool", "arguments" }` (same JSON as before). The main web API no longer exposes filesystem access.

---

## Cursor

Workspace file **[`.cursor/mcp.json`](../.cursor/mcp.json)** runs stdio mode (no `--http`).

---

## Commands

```bash
# Stdio MCP (default) — host spawns this; stdin/stdout = JSON-RPC
cd MyMcpServer
dotnet run

# HTTP MCP — Streamable HTTP + legacy SSE at /mcp
dotnet run -- --http
# or:  set MCP_TRANSPORT=http   (Linux/macOS: export MCP_TRANSPORT=http)

# Visual Studio / Rider: use launch profile "http" (adds --http + Kestrel URLs)
dotnet run --launch-profile http
```

Default URLs (HTTP profile): **https://localhost:7087**, **http://localhost:5084**

- **`GET /health`** — liveness (no API key); includes **`root`** (filesystem allowed root).
- **`POST /invoke`** — JSON `{ "tool", "arguments" }` for **`list_directory`** / **`read_file`** (used by **ChatApp**). Protected by **`X-Api-Key`** when `McpHttp:ApiKey` is set.
- **`/mcp`** — Streamable HTTP MCP (same API key rule as `/invoke`).

---

## Configuration

**`appsettings.json`**

```json
"Filesystem": {
  "AllowedRoot": ""
},
"McpHttp": {
  "ApiKey": ""
}
```

- **`Filesystem:AllowedRoot`**: folder tools may access; empty = process working directory.
- Empty **`McpHttp:ApiKey`**: `/mcp` and `/invoke` are open (**dev only** on localhost).
- Set a secret + send **`X-Api-Key`** from **ChatApp** (`McpServer:ApiKey`) and MCP HTTP clients in production.

Override with env: **`McpHttp__ApiKey`**.

Non-development: **HTTPS redirection** is enabled. Terminate TLS at your proxy in production.

---

## Add tools

- Classes with **`[McpServerToolType]`** + static tools: picked up by **`WithToolsFromAssembly`** (e.g. `SampleTools`, `ExtraTools`).
- **`FilesystemTools`** is registered with **`WithTools<FilesystemTools>()`** in `Program.cs` (DI + instance methods).

---

## Publish

```bash
dotnet publish MyMcpServer/MyMcpServer.csproj -c Release -o ./out/mcp
```

- **Container / cloud (HTTP):** run with **`MCP_TRANSPORT=http`** or pass **`--http`** as args, set **`ASPNETCORE_URLS`**, and configure **`McpHttp:ApiKey`**.

- **Stdio binary for Cursor:** run the published **`MyMcpServer`** executable without `--http`.

---

## Logging (stdio)

Console logging uses **stderr** only so **stdout** stays clean for MCP.
