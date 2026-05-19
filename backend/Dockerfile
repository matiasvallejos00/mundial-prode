# ── Build stage ───────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY *.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app

# ── Runtime stage ─────────────────────────────────────────────────────────────
# Usamos la imagen Debian completa en vez de la minimalista
# para tener ca-certificates y poder hacer HTTPS hacia api-football
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Instalar ca-certificates para que HTTPS funcione desde el contenedor
RUN apt-get update && \
    apt-get install -y --no-install-recommends ca-certificates openssl libssl3 && \
    update-ca-certificates && \
    rm -rf /var/lib/apt/lists/*

COPY --from=build /app .

EXPOSE 5000
# PORT is set by Render; fallback to 5000 for local Docker
CMD sh -c "ASPNETCORE_URLS=http://+:${PORT:-5000} dotnet MundialProde.dll"
