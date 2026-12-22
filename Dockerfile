# ── Build stage ───────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ConnectorDB.csproj .
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app/publish

# ── Runtime stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copy published app
COPY --from=build /app/publish .

# Download the database from GitHub Releases at build time. It is a slimmed, gzipped copy
# (scripts/make_deploy_db.py: hidden *_unverified and *_bak tables removed) - about 47 MB instead of 677 MB.
# The build fails - and Railway keeps the last good deploy running - if the download fails,
# the file will not unzip, or the result is not a SQLite database.
RUN mkdir -p /app/Data && \
    apt-get update && apt-get install -y curl && \
    curl -fL --retry 3 -o /app/Data/connectors-v45.db.gz \
    "https://github.com/majbummer/molly-connector/releases/download/v1.0/connectors-v45.db.gz" && \
    gunzip -f /app/Data/connectors-v45.db.gz && \
    head -c 15 /app/Data/connectors.db | grep -q "SQLite format 3" && \
    apt-get remove -y curl && apt-get autoremove -y && \
    rm -rf /var/lib/apt/lists/*

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "ConnectorDB.dll"]
