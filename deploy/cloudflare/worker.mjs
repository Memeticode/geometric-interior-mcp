import { DurableObject } from "cloudflare:workers";

const PORT = 8080;
const IDLE_MS = 15 * 60 * 1000;
const INSTANCE = "standard-1"; // 4 GiB; benchmark the CPU-based WebGL renderer.

export class GeometricInteriorContainer extends DurableObject {
  starting;

  constructor(ctx, env) {
    super(ctx, env);
    if (ctx.container?.running) {
      ctx.blockConcurrencyWhile(() => ctx.container.setInactivityTimeout(IDLE_MS));
    }
  }

  async ensureReady() {
    const container = this.ctx.container;
    if (!container) throw new Error("Container binding is unavailable");
    if (!container.running) {
      // All rendering assets are bundled; runtime Internet access is unnecessary.
      container.start({
        image: container.images.base,
        instance: INSTANCE,
        enableInternet: false,
      });
    }
    await container.setInactivityTimeout(IDLE_MS);

    const port = container.getTcpPort(PORT);
    const deadline = Date.now() + 60_000;
    while (Date.now() < deadline) {
      try {
        const response = await port.fetch("http://container/", {
          signal: AbortSignal.timeout(1000),
        });
        const ready = response.ok;
        await response.body?.cancel();
        if (ready) return;
      } catch {
        // Retry startup probes only; never automatically retry an MCP tool call.
      }
      await scheduler.wait(250);
    }
    throw new Error("Container did not become ready within 60 seconds");
  }

  async fetch(request) {
    try {
      this.starting ??= this.ensureReady().finally(() => { this.starting = undefined; });
      await this.starting;
      const url = new URL(request.url);
      url.protocol = "http:";
      url.host = "container";
      const forwarded = new Request(url, request);
      forwarded.headers.delete("host");
      // Pass the body through unchanged, including MCP streaming responses.
      return await this.ctx.container.getTcpPort(PORT).fetch(forwarded);
    } catch (error) {
      console.error("MCP container request failed", error);
      return new Response("MCP service temporarily unavailable", {
        status: 503,
        headers: { "Retry-After": "5", "Cache-Control": "no-store" },
      });
    }
  }
}

export default {
  async fetch(request, env) {
    const path = new URL(request.url).pathname;
    if (path !== "/" && path !== "/mcp" && path !== "/mcp/") {
      return new Response("Not found", { status: 404 });
    }
    if (!["GET", "HEAD", "POST", "DELETE", "OPTIONS"].includes(request.method)) {
      return new Response("Method not allowed", { status: 405 });
    }
    // Stable identity: arbitrary URLs cannot create additional container instances.
    return env.MCP_CONTAINER.getByName("primary").fetch(request);
  },
};
