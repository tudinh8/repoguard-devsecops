ARG GITLEAKS_VERSION=8.28.0
FROM ghcr.io/gitleaks/gitleaks:v${GITLEAKS_VERSION} AS gitleaks

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/RepoGuard.Api/ src/RepoGuard.Api/
RUN dotnet publish src/RepoGuard.Api/RepoGuard.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update \
    && apt-get install -y --no-install-recommends git ca-certificates \
    && rm -rf /var/lib/apt/lists/*
COPY --from=gitleaks /usr/bin/gitleaks /usr/local/bin/gitleaks
WORKDIR /app
COPY --from=build /app/publish .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "RepoGuard.Api.dll"]
