#!/usr/bin/env node
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";
import { z } from "zod";
import { BoneVNClient, BoneVNError, DEFAULT_BASE_URL } from "./client.js";

const API_KEY = process.env.BONEVN_API_KEY ?? "";
const BASE_URL = process.env.BONEVN_BASE_URL ?? DEFAULT_BASE_URL;

if (!API_KEY.trim()) {
  // Fail fast with a clear message on stderr; stdout is reserved for the MCP protocol.
  console.error(
    "[bonevn-mcp] BONEVN_API_KEY is not set. Configure it in the MCP server's env " +
      "(e.g. the `env` block of your client config) before starting the server.",
  );
  process.exit(1);
}

const client = new BoneVNClient(API_KEY, { baseUrl: BASE_URL });

const server = new McpServer({
  name: "bonevn-mcp-server",
  version: "1.0.0",
});

/** Serialise a successful API payload as pretty JSON text content. */
function ok(data: unknown) {
  return { content: [{ type: "text" as const, text: JSON.stringify(data, null, 2) }] };
}

/** Turn any thrown error into an isError MCP result with a useful, structured message. */
function fail(err: unknown) {
  if (err instanceof BoneVNError) {
    const payload = {
      ok: false,
      http_status: err.status,
      error: err.code,
      message: err.body.message ?? err.message,
      ...(err.retryAfter !== undefined ? { retry_after: err.retryAfter } : {}),
      details: err.body,
    };
    return { isError: true, content: [{ type: "text" as const, text: JSON.stringify(payload, null, 2) }] };
  }
  const message = err instanceof Error ? err.message : String(err);
  return { isError: true, content: [{ type: "text" as const, text: JSON.stringify({ ok: false, error: "client_error", message }, null, 2) }] };
}

/** Run a handler, converting both API errors and unexpected throws into MCP error results. */
async function guard(fn: () => Promise<{ content: { type: "text"; text: string }[] }>) {
  try {
    return await fn();
  } catch (err) {
    return fail(err);
  }
}

// --- Account & catalog -----------------------------------------------------

server.registerTool(
  "bonevn_get_balance",
  {
    title: "Get wallet balance",
    description: "Returns the current BoneVN wallet balance (VND) for the configured API key.",
    inputSchema: {},
  },
  () => guard(async () => ok(await client.getBalance())),
);

server.registerTool(
  "bonevn_list_services",
  {
    title: "List services",
    description:
      "Lists available BoneVN services with YOUR effective price (VND) and live state " +
      "(active | paused | down). Call this before submitting to confirm the exact service name, " +
      "price and whether it is currently active. price is null for order-priced services.",
    inputSchema: {},
  },
  () => guard(async () => ok(await client.listServices())),
);

// --- Orders ----------------------------------------------------------------

const orderBodyShape = {
  service: z
    .string()
    .describe("Live service name, e.g. getcookie, faceid, friend, unlock. Use bonevn_list_services for the exact list."),
  accounts: z
    .array(z.string())
    .min(1)
    .describe(
      "One account per item. STRICT format: ':' is the only separator. Shapes depend on the service " +
        "(e.g. getcookie: user:pass or user:pass:cookie). A single bad line rejects the whole order (422 invalid_line_format).",
    ),
  options: z
    .record(z.unknown())
    .optional()
    .describe("Per-service extras (region, product_code, ...). See the `options` field of bonevn_list_services. An unknown key is rejected (422 unknown_option)."),
};

server.registerTool(
  "bonevn_validate_order",
  {
    title: "Validate an order (dry run)",
    description:
      "Dry-runs an order payload (service name + options + line format). Creates nothing and costs nothing. " +
      "Does NOT check balance, ownership, cooldown, service state or price, so valid:true is not a promise submit will succeed.",
    inputSchema: orderBodyShape,
  },
  (args) => guard(async () => ok(await client.validateOrder(args))),
);

server.registerTool(
  "bonevn_submit_order",
  {
    title: "Submit an order",
    description:
      "Submits an order. Money is reserved now and charged on success. An Idempotency-Key is sent automatically " +
      "(a fresh UUID) unless you pass idempotency_key. IMPORTANT: to safely retry after a 5xx/timeout, re-send the " +
      "SAME idempotency_key — switching keys is what creates a duplicate paid order. Save the returned order_id, then poll " +
      "bonevn_get_order. Read the `skipped` buckets (arrays of usernames dropped before billing).",
    inputSchema: {
      ...orderBodyShape,
      idempotency_key: z
        .string()
        .optional()
        .describe("Unique string per order (a UUID). Reuse the same key to retry an uncertain submit without double-charging. Omit to auto-generate."),
    },
  },
  (args) =>
    guard(async () =>
      ok(
        await client.submitOrder({
          service: args.service,
          accounts: args.accounts,
          options: args.options,
          idempotencyKey: args.idempotency_key,
        }),
      ),
    ),
);

server.registerTool(
  "bonevn_get_order",
  {
    title: "Get order status",
    description:
      "Returns an order's status (queued | processing | completed | failed) and billing_status (pending -> settled). " +
      "Poll until status is completed or failed.",
    inputSchema: {
      order_id: z.string().describe("order_id returned by bonevn_submit_order."),
    },
  },
  (args) => guard(async () => ok(await client.getOrder(args.order_id))),
);

server.registerTool(
  "bonevn_get_order_results",
  {
    title: "Download order results",
    description:
      "Returns per-account results. success rows carry the deliverable in `results`; it is null for non-success rows. " +
      "`billable` is the source of truth for what was charged. Optionally filter by category or result_type.",
    inputSchema: {
      order_id: z.string().describe("order_id."),
      category: z.enum(["success", "failed", "refunded"]).optional().describe("Filter by bucket."),
      result_type: z.string().optional().describe("Filter by granular type, e.g. banned."),
    },
  },
  (args) =>
    guard(async () =>
      ok(await client.getOrderResults(args.order_id, { category: args.category, resultType: args.result_type })),
    ),
);

server.registerTool(
  "bonevn_cancel_order",
  {
    title: "Cancel pending accounts in an order",
    description:
      "Cancels every account no worker has picked up yet; running/finished ones continue and are refunded on settle. " +
      "Only works while the order is active with pending accounts (otherwise 409).",
    inputSchema: {
      order_id: z.string().describe("order_id."),
    },
  },
  (args) => guard(async () => ok(await client.cancelOrder(args.order_id))),
);

// --- Convenience: full getcookie flow --------------------------------------

const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms));

server.registerTool(
  "bonevn_get_cookies",
  {
    title: "Get cookies (submit + poll + download)",
    description:
      "High-level helper for the getcookie service: submits user:pass accounts, polls until the order finishes, " +
      "then downloads results and returns the .ROBLOSECURITY cookies per account. Blocks until done or timeout. " +
      "For other services or finer control, use bonevn_submit_order + bonevn_get_order + bonevn_get_order_results.",
    inputSchema: {
      accounts: z
        .array(z.string())
        .min(1)
        .describe("user:pass lines (getcookie also accepts user:pass:cookie)."),
      timeout_seconds: z
        .number()
        .int()
        .positive()
        .max(1800)
        .optional()
        .describe("Max seconds to wait for the order to finish (default 600)."),
    },
  },
  (args) =>
    guard(async () => {
      const submit = await client.submitOrder({ service: "getcookie", accounts: args.accounts });
      const orderId = submit.order_id as string | undefined;
      if (!orderId) {
        return ok({ ok: false, error: "no_order_id", message: "Submit succeeded but returned no order_id.", submit });
      }

      const deadline = Date.now() + (args.timeout_seconds ?? 600) * 1000;
      let status = String(submit.status ?? "pending");

      while (Date.now() < deadline) {
        await sleep(3000);
        const statusResp = await client.getOrder(orderId);
        const order = (statusResp.order ?? {}) as Record<string, unknown>;
        status = String(order.status ?? status);
        if (status === "completed" || status === "failed") break;
      }

      if (status !== "completed" && status !== "failed") {
        return ok({ ok: false, error: "timeout", order_id: orderId, message: `Order did not finish in time (last status: ${status}).` });
      }

      const resultsResp = await client.getOrderResults(orderId);
      const items = Array.isArray(resultsResp.items) ? (resultsResp.items as Record<string, unknown>[]) : [];

      const cookies: Record<string, string> = {};
      const failed: Record<string, string> = {};
      for (const item of items) {
        const account = typeof item.account === "string" ? item.account : null;
        if (!account) continue;
        const cookie = extractCookie(item.results);
        if (cookie) cookies[account] = cookie;
        else failed[account] = String(item.result_type ?? item.category ?? "failed");
      }

      return ok({
        ok: true,
        order_id: orderId,
        status,
        skipped: submit.skipped ?? {},
        cookies,
        failed,
        counts: { cookies: Object.keys(cookies).length, failed: Object.keys(failed).length },
      });
    }),
);

/** Pull the .ROBLOSECURITY value out of a result token (string or object), trimming to the warning marker. */
function extractCookie(results: unknown): string | null {
  let raw: string | null = null;
  if (typeof results === "string") {
    raw = results;
  } else if (results && typeof results === "object") {
    const obj = results as Record<string, unknown>;
    for (const key of ["cookie", "cookies", ".ROBLOSECURITY", "roblosecurity", "security_token", "securitytoken", "token", "value"]) {
      if (typeof obj[key] === "string") {
        raw = obj[key] as string;
        break;
      }
    }
  }
  if (!raw || !raw.trim()) return null;
  raw = raw.trim();
  const marker = raw.indexOf("_|WARNING");
  if (marker > 0) raw = raw.slice(marker);
  return raw;
}

// --- Boot ------------------------------------------------------------------

async function main() {
  const transport = new StdioServerTransport();
  await server.connect(transport);
  console.error("[bonevn-mcp] server running on stdio");
}

main().catch((err) => {
  console.error("[bonevn-mcp] fatal:", err);
  process.exit(1);
});
