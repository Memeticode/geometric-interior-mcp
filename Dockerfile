# syntax=docker/dockerfile:1
# Keep this aligned with Microsoft.Playwright in GeometricInteriorMcp.csproj.
ARG PLAYWRIGHT_VERSION=1.65.2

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
# Generate this before publish so the existing MSBuild copy rule sees it.
COPY --from=renderer /renderer/dist/renderer.js src/GeometricInteriorMcp/Renderer/dist/renderer.js
RUN dotnet publish src/GeometricInteriorMcp/GeometricInteriorMcp.csproj \
    --configuration Release --no-restore --output /out /p:UseAppHost=false \
    && test -s /out/Renderer/dist/renderer.js

# Includes matching browser binaries, Linux dependencies and .NET 10.
# This convenient first deployment image is larger than a custom Chromium-only image.
FROM mcr.microsoft.com/playwright/dotnet:v${PLAYWRIGHT_VERSION}-noble AS runtime
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    PLAYWRIGHT_BROWSERS_PATH=/ms-playwright \
    DOTNET_EnableDiagnostics=0
WORKDIR /app
COPY --from=build --chown=pwuser:pwuser /out/ ./
USER pwuser
EXPOSE 8080
# The existing root route checks the HTTP process, not WebGL rendering readiness.
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD curl --fail --silent http://127.0.0.1:8080/ > /dev/null || exit 1
ENTRYPOINT ["dotnet", "GeometricInteriorMcp.dll"]
