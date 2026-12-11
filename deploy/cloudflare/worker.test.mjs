// Tests the wrapper with a simulated platform; no Cloudflare or Docker calls.
import { readFile } from "node:fs/promises";
import assert from "node:assert/strict";
import test from "node:test";

const source = (await readFile(new URL("./worker.mjs", import.meta.url), "utf8"))
  .replace('import { DurableObject } from "cloudflare:workers";',
    'class DurableObject { constructor(ctx, env) { this.ctx = ctx; this.env = env; } }');
const { default: worker, GeometricInteriorContainer } = await import(
  `data:text/javascript;base64,${Buffer.from(source).toString("base64")}`
);

test("unknown routes do not provision a container", async () => {
  const env = { MCP_CONTAINER: { getByName() { throw new Error("must not run"); } } };
  const response = await worker.fetch(new Request("https://mcp.example.org/admin"), env);
  assert.equal(response.status, 404);
});

test("MCP requests use one stable container identity", async () => {
  const seen = [];
  const env = { MCP_CONTAINER: { getByName(name) {
    seen.push(name);
    return { fetch: async () => new Response("ok") };
  } } };
  await worker.fetch(new Request("https://mcp.example.org/mcp"), env);
  await worker.fetch(new Request("https://mcp.example.org/mcp?test=1"), env);
  assert.deepEqual(seen, ["primary", "primary"]);
});

test("starts matching image then forwards method, body, headers and query", async () => {
  let startOptions;
  let idle;
  const port = { async fetch(input) {
    if (typeof input === "string") return new Response("healthy");
    assert.equal(input.url, "http://container/mcp?test=1");
    assert.equal(input.method, "POST");
    assert.equal(input.headers.get("content-type"), "application/json");
    assert.equal(await input.text(), '{"method":"tools/list"}');
    return new Response('data: {"result":{}}\n\n', {
      headers: { "Content-Type": "text/event-stream" },
    });
  } };
  const container = {
    running: false, images: { base: "image-id" },
    start(options) { startOptions = options; this.running = true; },
    async setInactivityTimeout(value) { idle = value; },
    getTcpPort(number) { assert.equal(number, 8080); return port; },
  };
  const object = new GeometricInteriorContainer({ container }, {});
  const response = await object.fetch(new Request("https://mcp.example.org/mcp?test=1", {
    method: "POST", headers: { "Content-Type": "application/json" },
    body: '{"method":"tools/list"}',
  }));
  assert.equal(startOptions.image, "image-id");
  assert.equal(startOptions.enableInternet, false);
  assert.equal(idle, 15 * 60 * 1000);
  assert.equal(response.headers.get("Content-Type"), "text/event-stream");
  assert.equal(await response.text(), 'data: {"result":{}}\n\n');
});
