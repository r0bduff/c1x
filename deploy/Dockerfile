# Build from the repo root:  docker build -f deploy/Dockerfile -t c1x-app .
#
# Build info (EP-Release-Pipeline/ST-01), reported by GET /api/v1/health. The workflows pass:
#   --build-arg VERSION=0.3.0-rc.2           full version (UAT rc or production release)
#   --build-arg COMMIT=a1b2c3d               short commit sha
#   --build-arg BUILT_AT=2026-12-07T15:00:00Z  UTC ISO-8601
# All optional: without them the image reports "<VersionPrefix>-local", commit "unknown",
# and the time the publish step ran (a cached rebuild with no changes keeps the earlier time;
# the workflows always pass BUILT_AT).

# ---- Stage 1: build the Angular app ----
FROM node:26-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build
# Output: /web/dist/web/browser

# ---- Stage 2: build and publish the .NET API ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
# Copy only project files first so `dotnet restore` is cached until dependencies change.
COPY global.json Directory.Build.props ./
COPY src/Plans.Core/Plans.Core.csproj src/Plans.Core/
COPY src/Plans.Data/Plans.Data.csproj src/Plans.Data/
COPY src/Plans.Pdf/Plans.Pdf.csproj   src/Plans.Pdf/
COPY src/Plans.Api/Plans.Api.csproj   src/Plans.Api/
RUN dotnet restore src/Plans.Api/Plans.Api.csproj
COPY src/ src/
# Declared here, after restore, so new build info doesn't invalidate the restore cache.
ARG VERSION=""
ARG COMMIT=""
ARG BUILT_AT=""
RUN dotnet publish src/Plans.Api/Plans.Api.csproj -c Release -o /app --no-restore \
      "-p:BuildVersion=${VERSION}" \
      "-p:BuildCommit=${COMMIT}" \
      "-p:BuiltAt=${BUILT_AT:-$(date -u +%Y-%m-%dT%H:%M:%SZ)}"

# ---- Stage 3: runtime image (no SDK, no Node) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist/web/browser ./wwwroot
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Run as the image's built-in non-root user.
USER $APP_UID
ENTRYPOINT ["dotnet", "Plans.Api.dll"]
