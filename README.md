# ChatAI — Full-Stack AI Chat Application

A full-stack AI chat application built with .NET Web API, Angular, MongoDB, and **Anthropic Claude** (via the unofficial [Anthropic.SDK](https://www.nuget.org/packages/Anthropic.SDK) NuGet package). Filesystem tools (`list_directory`, `read_file`) run only in **MyMcpServer** (local MCP + optional HTTP bridge); ChatApp calls **`POST /invoke`** on that server so disk access is not exposed on the main API.

---

## Architecture

```
FetchWebData/
├── backend/     → .NET Web API — chat API; forwards filesystem tools to **MyMcpServer** HTTP (`backend/FetchWebData.sln`)
├── MyMcpServer/ → One MCP server: **stdio** (default) or **HTTP** (`--http` / `MCP_TRANSPORT=http`). See `MyMcpServer/README.md`, `.cursor/mcp.json`
├── frontend/    → Angular 21 (standalone components)
```

**Data flow:**

1. Browser sends a message to the .NET API.
2. Claude is given tools `list_directory` and `read_file`. When it calls a tool, **ChatApp** sends **`POST {McpServer:BaseUrl}/invoke`** to **MyMcpServer** (HTTP mode). Paths are restricted to **`Filesystem:AllowedRoot`** on the machine running **MyMcpServer**, not ChatApp.
3. After tool rounds complete, the backend returns the assistant text to the client (chunked over SSE).
4. Messages and threads are persisted in MongoDB.

---

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| .NET SDK | 10.0+ | `dotnet --version` |
| Node.js | 20+ | `node --version` |
| npm | 10+ | `npm --version` |
| MongoDB | 7+ | Running on `localhost:27017` |
| Angular CLI | 21+ | `npm install -g @angular/cli` |
| Anthropic API key | — | From [Anthropic Console](https://console.anthropic.com/) |

---

## 1. Start MongoDB

Make sure MongoDB is running locally (default port `27017`):

```bash
# If installed as a service (Windows)
net start MongoDB

# Or start manually
mongod --dbpath C:\data\db
```

The database `chatapp` will be created automatically on first use.

---

## 2. Configure the Backend

Open `backend/appsettings.json` and set your **Anthropic API key** and model:

```json
{
  "MongoDB": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "chatapp"
  },
  "McpServer": {
    "Transport": "Http",
    "BaseUrl": "http://localhost:5084",
    "ApiKey": "",
    "Stdio": {
      "Command": "dotnet",
      "Arguments": [ "run", "--project", "../MyMcpServer/MyMcpServer.csproj", "--no-launch-profile" ],
      "WorkingDirectory": ""
    }
  },
  "AI": {
    "Provider": "anthropic",
    "ApiKey": "YOUR_ANTHROPIC_API_KEY_HERE",
    "Model": "claude-sonnet-4-20250514"
  }
}
```

- **ApiKey**: Your Anthropic API key (`sk-ant-...`).
- **Model**: Any model id supported by your account (see Anthropic docs).
- **McpServer:Transport**: **`Http`** — `POST {BaseUrl}/invoke` (run MyMcpServer with `--http`). **`Stdio`** — ChatApp spawns **MyMcpServer** as a subprocess (stdio MCP); no separate HTTP process needed for tools.
- **McpServer:BaseUrl** / **ApiKey**: Used when `Transport` is **`Http`** (same as before).
- **McpServer:Stdio**: Used when `Transport` is **`Stdio`** — `Command`, `Arguments`, optional `WorkingDirectory` (empty = `backend/` content root so `../MyMcpServer/...` resolves).

Alternatively, set configuration via environment variables:

```powershell
$env:AI__ApiKey = "sk-ant-..."
$env:AI__Model = "claude-sonnet-4-20250514"
$env:McpServer__BaseUrl = "http://localhost:5084"
$env:McpServer__Transport = "Stdio"
```

The Anthropic SDK also reads `ANTHROPIC_API_KEY` from the environment if you prefer not to put the key in `appsettings.json`.

---

## 3. MyMcpServer for chat filesystem tools

Choose one approach (see **`McpServer:Transport`** in `backend/appsettings.json`):

**A) `Transport`: `Http` (default)** — run **MyMcpServer** in HTTP mode (separate terminal):

```bash
dotnet run --project MyMcpServer/MyMcpServer.csproj --launch-profile http
```

**B) `Transport`: `Stdio`** — **ChatApp** starts **MyMcpServer** as a child process (stdio MCP). You do **not** need a second terminal or `--http` for tools; set **`Filesystem:AllowedRoot`** in `MyMcpServer/appsettings.json` (still applies to that process).

Set **`Filesystem:AllowedRoot`** in `MyMcpServer/appsettings.json` (or `Filesystem__AllowedRoot`) for either mode. See **`MyMcpServer/README.md`**.

**Cursor** uses its own stdio MCP via `.cursor/mcp.json` (independent of ChatApp).

---

## 4. Run the Backend

From the repo root (recommended):

```bash
dotnet run --project backend/ChatApp.csproj
```

Or open `backend/FetchWebData.sln` in Visual Studio / Rider and run **ChatApp**.

The API URL is defined in `backend/Properties/launchSettings.json` (default **http://localhost:5272**). Ensure the Angular services use the same base URL as your running API.

To verify threads: `http://localhost:5272/api/threads?userId=test`

If **MyMcpServer** is not running in HTTP mode, filesystem tool calls from the chat UI will fail for that turn.

---

## 5. Run the Frontend

```bash
cd frontend
npm install    # only needed on first run
ng serve
```

The Angular dev server starts at `http://localhost:4200`.

---

## 6. Using the App

1. Open `http://localhost:4200` in your browser.
2. A unique user ID is auto-generated and stored in `localStorage`.
3. Click the **+** button in the sidebar to start a new conversation.
4. Type a message and press **Enter** to send.
   - Ask about files under **MyMcpServer’s** `Filesystem:AllowedRoot` (with HTTP MCP running); the model uses `list_directory` and `read_file` via **`POST /invoke`**.
   - Use **Shift+Enter** for a newline within your message.
5. The AI response streams in token-by-token.
6. Use the sidebar to switch between conversations or delete them.

---

## API Reference

| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/api/threads?userId=` | List all threads for a user |
| `POST` | `/api/threads` | Create a new thread |
| `DELETE` | `/api/threads/{id}` | Delete a thread (and its messages) |
| `GET` | `/api/threads/{threadId}/messages` | Get all messages in a thread |
| `POST` | `/api/chat` | Send a message; returns SSE stream |

### Chat request body

```json
{
  "threadId": "...",
  "userId":   "...",
  "content":  "What files are in the backend folder?"
}
```

### SSE stream format

```
data: "Hello"

data: ", world"

data: [DONE]
```

---

## Development Notes

- **CORS** is configured to allow `http://localhost:4200` only. Update `Program.cs` for production.
- The thread title is auto-generated from the first message (first 60 characters).
- MCP filesystem access is limited to **`Filesystem:AllowedRoot`** on the machine running **MyMcpServer** (not ChatApp). Do not expose **MyMcpServer** HTTP to the public internet without **TLS + `McpHttp:ApiKey`** (or stronger auth).
- The `userId` is a UUID stored in `localStorage`; clearing it generates a new identity.
