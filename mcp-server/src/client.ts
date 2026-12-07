import { randomUUID } from "node:crypto";

/**
 * Thin typed client for the BoneVN developer API (https://api.bonevn.net).
 * Every request sends the API key in the X-API-Key header.
 */

export const DEFAULT_BASE_URL = "https://api.bonevn.net";

/** Shape the API returns on an error: { ok: false, error, message, ... }. */
export interface ApiError {
  ok: false;
  error: string;
  message?: string;
  /** Any extra fields the API attaches (invalid, allowed, limit, order_id, did_you_mean, ...). */
  [key: string]: unknown;
}

/** Thrown when the API responds with ok:false or a non-2xx body we could parse. */
export class BoneVNError extends Error {
  readonly status: number;
  readonly code: string;
  readonly retryAfter?: number;
  readonly body: Record<string, unknown>;

  constructor(status: number, body: Record<string, unknown>, retryAfter?: number) {
    const code = typeof body.error === "string" ? body.error : "http_error";
    const message = typeof body.message === "string" ? body.message : `Request failed (${status})`;
    super(`[${code}] ${message}`);
    this.name = "BoneVNError";
    this.status = status;
    this.code = code;
    this.retryAfter = retryAfter;
    this.body = body;
  }
}

export interface SubmitOrderInput {
  service: string;
  accounts: string[];
  options?: Record<string, unknown>;
  /** Supply to make a retry safe; omitted = a fresh UUID is generated. */
  idempotencyKey?: string;
}

export class BoneVNClient {
  private readonly apiKey: string;
  private readonly baseUrl: string;
  private readonly timeoutMs: number;

  constructor(apiKey: string, opts: { baseUrl?: string; timeoutMs?: number } = {}) {
    if (!apiKey || !apiKey.trim()) {
      throw new Error("Missing BoneVN API key.");
    }
    this.apiKey = apiKey.trim();
    this.baseUrl = (opts.baseUrl ?? DEFAULT_BASE_URL).replace(/\/+$/, "");
    this.timeoutMs = opts.timeoutMs ?? 60_000;
  }

  // --- Account -------------------------------------------------------------

  /** GET /v1/balance — current wallet balance in VND. */
  getBalance(): Promise<Record<string, unknown>> {
    return this.request("GET", "/v1/balance");
  }

  // --- Catalog -------------------------------------------------------------

  /** GET /v1/services — available services with your effective price and live state. */
  listServices(): Promise<Record<string, unknown>> {
    return this.request("GET", "/v1/services");
  }

  // --- Orders --------------------------------------------------------------

  /** POST /v1/orders/validate — dry-run a payload; creates nothing, costs nothing. */
  validateOrder(input: Omit<SubmitOrderInput, "idempotencyKey">): Promise<Record<string, unknown>> {
    return this.request("POST", "/v1/orders/validate", {
      body: { service: input.service, accounts: input.accounts, options: input.options },
    });
  }

  /** POST /v1/orders — submit an order. Money is reserved now, charged on success. */
  submitOrder(input: SubmitOrderInput): Promise<Record<string, unknown>> {
    const idempotencyKey = input.idempotencyKey?.trim() || randomUUID();
    return this.request("POST", "/v1/orders", {
      headers: { "Idempotency-Key": idempotencyKey },
      body: { service: input.service, accounts: input.accounts, options: input.options },
    });
  }

  /** GET /v1/orders/{id} — order status. */
  getOrder(orderId: string): Promise<Record<string, unknown>> {
    return this.request("GET", `/v1/orders/${encodeURIComponent(orderId)}`);
  }

  /** GET /v1/orders/{id}/results — per-account results. */
  getOrderResults(
    orderId: string,
    filters: { category?: string; resultType?: string } = {},
  ): Promise<Record<string, unknown>> {
    const query = new URLSearchParams();
    if (filters.category) query.set("category", filters.category);
    if (filters.resultType) query.set("result_type", filters.resultType);
    const qs = query.toString();
    return this.request(
      "GET",
      `/v1/orders/${encodeURIComponent(orderId)}/results${qs ? `?${qs}` : ""}`,
    );
  }

  /** POST /v1/orders/{id}/cancel — cancel every account no worker has picked up yet. */
  cancelOrder(orderId: string): Promise<Record<string, unknown>> {
    return this.request("POST", `/v1/orders/${encodeURIComponent(orderId)}/cancel`);
  }

  // --- Core ----------------------------------------------------------------

  private async request(
    method: string,
    path: string,
    opts: { headers?: Record<string, string>; body?: unknown } = {},
  ): Promise<Record<string, unknown>> {
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), this.timeoutMs);

    let response: Response;
    try {
      response = await fetch(`${this.baseUrl}${path}`, {
        method,
        headers: {
          "X-API-Key": this.apiKey,
          Accept: "application/json",
          ...(opts.body !== undefined ? { "Content-Type": "application/json" } : {}),
          ...opts.headers,
        },
        body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined,
        signal: controller.signal,
      });
    } catch (err) {
      clearTimeout(timer);
      if (err instanceof Error && err.name === "AbortError") {
        throw new Error(`Request to ${path} timed out after ${this.timeoutMs}ms.`);
      }
      throw new Error(`Network error calling ${path}: ${(err as Error).message}`);
    } finally {
      clearTimeout(timer);
    }

    const text = await response.text();
    let body: Record<string, unknown>;
    try {
      body = text ? (JSON.parse(text) as Record<string, unknown>) : {};
    } catch {
      throw new BoneVNError(response.status, {
        error: "non_json_response",
        message: `Non-JSON response (${response.status}): ${text.slice(0, 500)}`,
      });
    }

    if (!response.ok || body.ok === false) {
      const retryAfterHeader = response.headers.get("Retry-After");
      const retryAfter = retryAfterHeader ? Number(retryAfterHeader) : undefined;
      throw new BoneVNError(response.status, body, Number.isFinite(retryAfter!) ? retryAfter : undefined);
    }

    return body;
  }
}
