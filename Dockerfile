# syntax=docker/dockerfile:1

FROM node:24-bookworm-slim AS renderer
WORKDIR /renderer
COPY src/GeometricInteriorMcp/Renderer/package.json src/GeometricInteriorMcp/Renderer/package-lock.json ./
RUN npm ci --include=dev
COPY src/GeometricInteriorMcp/Renderer/render.js ./
RUN ./node_modules/.bin/esbuild render.js --bundle --format=iife --platform=browser --outfile=dist/renderer.js

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /source
COPY src/GeometricInteriorMcp/GeometricInteriorMcp.csproj src/GeometricInteriorMcp/
RUN dotnet restore src/GeometricInteriorMcp/GeometricInteriorMcp.csproj
COPY src/GeometricInteriorMcp/ src/GeometricInteriorMcp/
COPY --from=renderer /renderer/dist/renderer.js src/GeometricInteriorMcp/Renderer/dist/renderer.js
RUN dotnet publish src/GeometricInteriorMcp/GeometricInteriorMcp.csproj \
    --configuration Release --no-restore --output /out /p:UseAppHost=false \
    && test -s /out/Renderer/dist/renderer.js

# Runtime only: no .NET SDK, npm, Firefox, or WebKit.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS runtime
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    PLAYWRIGHT_BROWSERS_PATH=/ms-playwright \
    DOTNET_EnableDiagnostics=0
WORKDIR /app

# Use the driver bundled with the project's NuGet package so browser versions
# always match Microsoft.Playwright. This deployment targets Linux amd64.
# Mount the published files temporarily; copy the app into its own layer below.
RUN --mount=type=bind,from=build,source=/out,target=/installer \
    apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates curl libatomic1 \
    && /installer/.playwright/node/linux-x64/node \
       /installer/.playwright/package/cli.js install-deps chromium \
    && rm -rf /var/lib/apt/lists/* /var/cache/apt/archives/*

# Headless=true without a Channel uses Chromium's headless shell.
# Keep the browser in a separate layer from its operating-system dependencies.
RUN --mount=type=bind,from=build,source=/out,target=/installer \
    /installer/.playwright/node/linux-x64/node \
       /installer/.playwright/package/cli.js install --only-shell chromium \
    && chmod -R a+rX /ms-playwright

COPY --from=build --chown=app:app /out/ ./
USER app
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD curl --fail --silent http://127.0.0.1:8080/ > /dev/null || exit 1
ENTRYPOINT ["dotnet", "GeometricInteriorMcp.dll"]
