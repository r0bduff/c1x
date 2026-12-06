# Build from the repo root:  docker build -f deploy/Dockerfile -t c1x-app .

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
COPY src/Plans.Api/Plans.Api.csproj   src/Plans.Api/
RUN dotnet restore src/Plans.Api/Plans.Api.csproj
COPY src/ src/
RUN dotnet publish src/Plans.Api/Plans.Api.csproj -c Release -o /app --no-restore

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
