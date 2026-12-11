# Renderer reuse update

Copy the `src` and `tests` folders from this archive into the repository root,
merging folders and replacing the matching files. This update was prepared
against main commit fb0a476308bfa0fcb04c16771b36c95460443306. Review local edits before overwriting files.

## What changes

- The existing singleton now owns one Playwright driver, browser, and page.
- The browser and bundled renderer initialize lazily on the first request and
  remain available for subsequent requests while the container runs.
- A semaphore serializes access to the reusable page. A request waits at most
  15 seconds for the renderer; otherwise it returns a busy error.
- JavaScript evaluation is limited to 60 seconds. Cancellation and failures
  reset the browser so the next request initializes cleanly. Requests are not
  silently retried; this avoids changing randomized results behind the caller.
- MCP cancellation tokens flow into rendering. Cancellation during startup is
  checked after initialization; browser launch and page setup have their own
  20-second operation timeouts. The 60-second limit covers evaluation, not
  the entire request.
- Logs report queue, startup, evaluation, render-and-PNG, base64, decoding,
  total elapsed time, and output size. The library's renderStill API combines
  scene setup, drawing, and PNG encoding, so those are one measurement.
- Dependency injection disposes the browser when the application shuts down.

The default image size remains 512x512. Tool results still contain the PNG and
resolved configuration; internal timing data is only logged. Container size,
idle timeout, Dockerfile, and deployment configuration are unchanged.

This reuses the browser and page, not the underlying WebGL scene or context:
renderStill still creates and disposes its rendering resources on each call.
If that work dominates, the timing logs will identify the next optimization.

## Build locally (PowerShell, from repository root)

```powershell
Push-Location .\src\GeometricInteriorMcp\Renderer
npm ci
npx esbuild render.js --bundle --format=iife --platform=browser --outfile=dist/renderer.js
Pop-Location
dotnet build .\src\GeometricInteriorMcp\GeometricInteriorMcp.csproj -c Release
```

Both renderer source files must be deployed together: C# reads the internal
`timings` object added by the JavaScript wrapper. The Docker build already
rebundles JavaScript and publishes it, so committing the source files is enough
for your existing Cloudflare pipeline.

## Browser lifecycle smoke tests

The tests are a console project with no extra test-framework dependencies.
They use a small JavaScript fixture to verify page reuse, serialized concurrent
calls, cancellation of a hung render, recovery after a JavaScript failure, and
disposal. This is not a forced-browser-crash test.

Install the matching Playwright browser if it is not already installed. The
following installer command requires PowerShell 7 (`pwsh`):

```powershell
pwsh .\src\GeometricInteriorMcp\bin\Release\net10.0\playwright.ps1 install --only-shell chromium
dotnet run --project .\tests\RendererSmoke -c Release
```

To also run two real 512x512 renders and compare their PNG bytes, pass the bundle:

```powershell
dotnet run --project .\tests\RendererSmoke -c Release -- .\src\GeometricInteriorMcp\Renderer\dist\renderer.js
```

The fixture temporarily replaces renderer.js only in the smoke project's build
output. It does not edit the application's source or published bundle.

## Deploy and measure

1. Review and commit the three changed source files. Include the optional test
   project if desired. Push through your existing GitHub deployment workflow.
2. Use MCP Inspector to invoke generate_configured_image with
   `{"config":{"height":512,"aspect":"1:1"}}` twice consecutively.
3. Compare Cloudflare container logs. The first call should log `Chromium started`
   and `Renderer page and bundle ready`; the second should reuse them and have
   near-zero startup time.
4. Compare renderAndPng and total times. These are new measurements, not a
   guaranteed speedup. Large renderAndPng values point to scene/CPU work rather
   than browser launch. An idle container restart still needs a first startup.

## Validation performed

- .NET 10 Release build: passed, zero warnings and errors.
- Smoke test project Release build: passed, zero warnings and errors.
- JavaScript bundle build and syntax check: passed.
- Existing Cloudflare Worker tests: 3 passed.
- Git whitespace check: passed.
- Browser lifecycle and real rendering execution: NOT verified. The matching
  Chromium download returned HTTP 403 in the test environment; the installed
  system Chromium launcher also lacked its executable. No Cloudflare latency
  improvement has been measured yet.
