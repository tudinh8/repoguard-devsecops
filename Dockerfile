FROM golang:1 AS gitleaks
ARG GITLEAKS_VERSION=8.30.1
RUN git clone --quiet --depth 1 --branch v${GITLEAKS_VERSION} https://github.com/gitleaks/gitleaks.git /src \
    && cd /src \
    && go get -u ./... \
    && go mod tidy \
    && CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /out/gitleaks .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/RepoGuard.Api/ src/RepoGuard.Api/
RUN dotnet publish src/RepoGuard.Api/RepoGuard.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update \
    && apt-get install -y --no-install-recommends git ca-certificates \
    && rm -rf /var/lib/apt/lists/*
COPY --from=gitleaks /out/gitleaks /usr/local/bin/gitleaks
WORKDIR /app
COPY --from=build /app/publish .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "RepoGuard.Api.dll"]