# BoneVN MCP Server

An [MCP](https://modelcontextprotocol.io) server that exposes the **BoneVN developer API**
(`https://api.bonevn.net`) as tools, so an AI assistant (Claude, etc.) can check your balance,
list services, submit and track orders, and fetch Roblox `.ROBLOSECURITY` cookies directly.

It wraps the same API that the `BoneVN Cookie Tool` WinForms app uses — but the full API, not just `getcookie`.

## Tools

| Tool | Endpoint | What it does |
|------|----------|--------------|
| `bonevn_get_balance` | `GET /v1/balance` | Wallet balance (VND). |
| `bonevn_list_services` | `GET /v1/services` | Services with your effective price + live state. |
| `bonevn_validate_order` | `POST /v1/orders/validate` | Dry-run a payload (free, creates nothing). |
| `bonevn_submit_order` | `POST /v1/orders` | Submit an order (any service). Auto-generates an Idempotency-Key. |
| `bonevn_get_order` | `GET /v1/orders/{id}` | Order status + billing status. |
| `bonevn_get_order_results` | `GET /v1/orders/{id}/results` | Per-account results (deliverables / failure reasons). |
| `bonevn_cancel_order` | `POST /v1/orders/{id}/cancel` | Cancel pending accounts. |
| `bonevn_get_cookies` | (composite) | getcookie end-to-end: submit → poll → return cookies per account. |

## Requirements

- Node.js 18+ (uses the built-in `fetch`).
- A BoneVN API key.

## Build

```powershell
cd d:\Project\RobloxCookieTool\mcp-server
npm install
npm run build
```

Output lands in `dist/`. Start it manually with `npm start` (it talks MCP over stdio and waits for a client).

## Configuration

The server reads its key from the environment — it is **never** passed in by the AI:

| Variable | Required | Default | Purpose |
|----------|----------|---------|---------|
| `BONEVN_API_KEY` | yes | — | Your API key (sent as `X-API-Key`). |
| `BONEVN_BASE_URL` | no | `https://api.bonevn.net` | Override the API base URL. |

If `BONEVN_API_KEY` is missing, the server prints a message to stderr and exits.

## Register with an MCP client

### Claude Code (CLI)

```powershell
claude mcp add bonevn --env BONEVN_API_KEY=BONE_xxxx.your-secret -- node d:\Project\RobloxCookieTool\mcp-server\dist\index.js
```

### Claude Desktop / generic JSON config

Add to your client's MCP config (e.g. `claude_desktop_config.json`):

```json
{
  "mcpServers": {
    "bonevn": {
      "command": "node",
      "args": ["d:\\Project\\RobloxCookieTool\\mcp-server\\dist\\index.js"],
      "env": {
        "BONEVN_API_KEY": "BONE_xxxx.your-secret"
      }
    }
  }
}
```

Restart the client; the eight `bonevn_*` tools appear.

## Notes

- **Idempotency.** `bonevn_submit_order` sends a fresh UUID `Idempotency-Key` per call. To retry an
  uncertain submit (a 5xx/timeout) without double-charging, pass the **same** `idempotency_key` again —
  do not switch keys. See the developer API doc for the full idempotency contract.
- **Errors** come back as an `isError` result whose text is JSON: `{ ok:false, http_status, error, message, details }`,
  preserving the API's error code (e.g. `insufficient_funds`, `invalid_line_format`) and any extra fields.
- Keep your API key private: it lives only in the server's environment, not in prompts or tool arguments.
