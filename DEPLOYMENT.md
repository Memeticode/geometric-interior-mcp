# Geometric Interior MCP — deployment draft

Prepared 2026-12-11 against Memeticode/geometric-interior-mcp commit
431c05284535ae161ab1dccff5a7f8a1d10e2584.

This is a draft deployment overlay, not a complete copy of the application.
Copy its files into the existing repository root, preserving the deploy/ directory.
It adds Docker and Cloudflare hosting files; it does not replace your C# source.
No resources have been deployed and no DNS records have been changed.

## What is included

| File | Purpose |
| --- | --- |
| Dockerfile | Builds the renderer and .NET service, then packages matching Playwright browsers. |
| .dockerignore | Keeps local builds, dependencies, credentials and development files out of the build context. |
| compose.yaml | Runs the Linux container locally on localhost:5050. |
| package.json and package-lock.json | Pins the separate deployment CLI to Wrangler 4.173.1. |
| wrangler.jsonc | Declares the custom domain, container image, and Durable Object binding. |
| deploy/cloudflare/worker.mjs | Starts the container and forwards MCP requests. |
| deploy/cloudflare/worker.test.mjs | Mocked routing/startup tests; does not prove platform or renderer compatibility. |

The root package.json is for deployment tooling. Your existing Renderer/package.json
continues to manage the image library and esbuild independently.

## Architecture and defaults

The existing website stays on Cloudflare Pages at geometric-interior.org.
The MCP endpoint will be https://mcp.geometric-interior.org/mcp.
A Worker routes to the same Durable Object name (primary); the object starts one
linux/amd64 container running ASP.NET Core and Chromium on port 8080.

This uses the currently documented native Durable Object Container API, not the
older @cloudflare/containers Container subclass. Wrangler is selected to keep this
draft small and permit direct schema validation. Cloudflare also recommends its
new cf CLI for new projects; do not mix its configuration format into wrangler.jsonc.

The proposed instance is standard-1 (4 GiB RAM, 0.5 vCPU). This is a starting point,
not a measured resource requirement. CPU-based WebGL may need a larger instance.
The deployment limits container count to one and has no load balancer pool.

The container sleeps after approximately 15 minutes of inactivity and starts again
when requested. The service remains deployed when your PC is off. This is not a
promise of a permanently warm process: expect cold-start delay. Sleeping discards
in-memory state and generated files; resolved configs already returned to clients
remain useful. No persistent image storage is included.

Internet access from the running container is disabled: your library, browser,
and bundle are all baked into the image. Image builds still download dependencies.

## 1. Local requirements

- Docker Desktop running Linux containers. Check with docker info.
- Node.js/npm compatible with the pinned Wrangler package.
- Existing repository checkout including the committed renderer package-lock.json.
- No local .NET SDK is required to build this Dockerfile: the build stage has it.

From the repository root, after copying the draft files:

```powershell
npm ci
npm run check:worker
npm test

docker compose build
docker compose up -d
docker compose logs -f mcp
```

If your earlier dotnet run server occupies port 5050, stop it first.
The default Compose binding exposes the service only on local loopback.
Compose's 1 GiB shared-memory setting is local-only; it does not configure Cloudflare.

Open http://localhost:5050/. The root greeting proves only that ASP.NET is listening.
In Inspector connect to http://localhost:5050/mcp using Streamable HTTP.

Required render smoke checks:

1. Run generate_random_image at 512 x 512; inspect a valid visible PNG.
2. Copy its structuredContent (the object containing config).
3. Call generate_configured_image with that object; compare the result.
4. Repeat on the same Linux image and browser. Do not expect byte-identical pixels
   compared with your Windows GPU; library determinism is browser/device-specific.
5. Try a deliberately invalid control, such as hue: 2; it should fail validation.
6. Observe memory, latency, and repeat-call behavior before sizing the hosted service.

```powershell
docker stats
docker compose down
```

## 2. Docker build details

Stage 1 installs the renderer's locked npm dependencies and runs esbuild. Stage 2
publishes .NET 10 after copying the generated bundle into Renderer/dist, allowing
your existing project copy rule to pick it up. The build fails if the published
bundle is missing.

The runtime uses mcr.microsoft.com/playwright/dotnet:v1.65.2-noble to match the
current Microsoft.Playwright NuGet version. It includes browsers, Linux libraries,
and the .NET SDK/runtime. It is intentionally a convenient, relatively large first
image, not a minimal production image. Node build tools are not copied from stage 1.
The service runs as pwuser. This does not enable Chromium's optional sandbox by itself;
the current application uses Playwright's default Chromium launch behavior and only
executes bundled, trusted renderer code.

When upgrading Microsoft.Playwright, update PLAYWRIGHT_VERSION in the Dockerfile
and rebuild together. For stricter reproducibility, pin base image digests after
validating a build. NuGet dependency locking is not added by this draft.

## 3. Cloudflare prerequisites

Use the Cloudflare account managing geometric-interior.org. Enable the Workers Paid
plan and Containers access. Docker must be running during deployment because the
CLI builds and uploads the image. This deployment incurs hosting usage charges.

The subdomain mcp.geometric-interior.org must be available. If you previously created
a Tunnel or DNS record for that exact name, remove/reconcile it deliberately before
creating the Worker custom domain. Do not change the apex site's Pages configuration.

The default draft exposes your existing MCP tools without authentication. Anyone
able to reach the endpoint can invoke rendering and consume resources. This is
appropriate only for a deliberate public development test, not a private, unattended
service. Before persistent public operation, implement MCP-compatible authentication
(such as OAuth), render concurrency limits, cancellation/timeouts and an image-size
budget. A Cloudflare email challenge is not a substitute for MCP client authentication.
No access-control implementation is claimed by this draft.

## 4. Deploy when ready

Run these commands from the repository root. Login is interactive and selects the
account; the draft intentionally contains no account ID, token, or secret.

```powershell
npx wrangler login
npx wrangler whoami
npm run deploy
```

The deploy command publishes the Worker and container and creates its custom-domain
mapping. It does not deploy the existing geometric-interior-app website.

Cloudflare may take several minutes to provision the first container application.
Inspect its status and logs:

```powershell
npx wrangler containers list
npm run logs
```

After provisioning, open https://mcp.geometric-interior.org/ and repeat the render
smoke checks through Inspector at https://mcp.geometric-interior.org/mcp.
Do not repeatedly invoke deployment just because the first container is provisioning.

Both workers.dev and preview URLs are disabled. Only the configured custom domain
is intended as the entrypoint. The Worker forwards the request method, body, and query
string and returns the container response without parsing or buffering MCP images/SSE.
There is no automatic retry of tool calls. Startup probes are retried for up to 60 seconds.

The root route is used for readiness. It does not verify that Chromium can render.
The Docker HEALTHCHECK is useful locally; the Cloudflare Worker performs its own
HTTP probe and does not depend on the Docker health status.

## 5. Connect ChatGPT after the hosted smoke check

Create a custom MCP plugin using Server URL:

https://mcp.geometric-interior.org/mcp

For an explicitly public test of this draft, the server has no authentication.
For private use, complete the authentication implementation before connecting it as
an unattended service. Review that the image tools are discovered, install the plugin,
and select it in a conversation. This draft does not automatically install a plugin.

## WebGL troubleshooting

Docker/HTTP success does not establish WebGL2 support. If Chromium reports WebGL2
unavailable, try an explicit software-rendering launch configuration in
Rendering/GeometricInteriorRenderer.cs and rebuild:

```csharp
new BrowserTypeLaunchOptions
{
    Headless = true,
    Args = [
        "--use-gl=angle",
        "--use-angle=swiftshader",
        "--enable-unsafe-swiftshader"
    ]
}
```

These are opt-in software-renderer flags for this bundled trusted workload; they
are not included automatically and do not guarantee host compatibility. Do not add
--disable-gpu: that can undermine the rendering path we need. If rendering still
fails, inspect Chromium launch errors, runtime memory limits and supported flags
for the pinned Chromium build rather than treating the root greeting as success.

## What remains before unattended use

- Real authentication/authorization appropriate to the chosen MCP client.
- A semaphore or bounded render queue inside the C# renderer; one container does
  not mean one concurrent request.
- A render deadline that closes the browser on timeout. A Worker request timeout
  alone is not proof the C# rendering operation was canceled.
- Conservative width/height and request limits; the library's maximum 4096 x 4096
  can be expensive with browser postprocessing.
- Optional browser reuse after measuring the current per-call browser launch.
- A tested hosted WebGL2 smoke result and an observed CPU/memory budget.

## Validation completed for this draft

- Repository paths, framework, Playwright version and bundle copy rule reviewed.
- wrangler.jsonc validated against the installed Wrangler 4.173.1 JSON schema.
- Worker JavaScript syntax checked.
- Mocked Worker routing/startup behavior tested (see test file).
- Docker and .NET execution were unavailable in the drafting environment.
  The Docker build, C# execution, GPU/software rendering, DNS, Cloudflare provisioning,
  and ChatGPT image presentation have NOT been verified.

## References

- https://github.com/Memeticode/geometric-interior-mcp/tree/431c05284535ae161ab1dccff5a7f8a1d10e2584
- https://playwright.dev/dotnet/docs/docker
- https://developers.cloudflare.com/containers/get-started/
- https://developers.cloudflare.com/containers/configuration/wrangler/
- https://developers.cloudflare.com/containers/platform/pricing/
