# Multi-stage build for the Spending Tracker (API + Blazor UI in one image).
# Output is framework-dependent and architecture-neutral, so the same Dockerfile builds
# natively on the Pi (arm64) or on an x86 machine - Docker pulls the matching base images.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, using only the project files, so this layer stays cached until dependencies change.
COPY StavSpendingTracker.slnx ./
COPY src/StavSpendingTracker.Domain/StavSpendingTracker.Domain.csproj src/StavSpendingTracker.Domain/
COPY src/StavSpendingTracker.DAL/StavSpendingTracker.DAL.csproj src/StavSpendingTracker.DAL/
COPY src/StavSpendingTracker.UI/StavSpendingTracker.UI.csproj src/StavSpendingTracker.UI/
COPY src/StavSpendingTracker.Api/StavSpendingTracker.Api.csproj src/StavSpendingTracker.Api/
RUN dotnet restore src/StavSpendingTracker.Api/StavSpendingTracker.Api.csproj

COPY src/ src/
RUN dotnet publish src/StavSpendingTracker.Api/StavSpendingTracker.Api.csproj \
    -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Folder for the cookie-protection keys; owned by the non-root 'app' user so the volume is writable.
RUN mkdir -p /app/keys && chown app:app /app/keys

COPY --from=build /app/publish .

# The base image already listens on port 8080 (ASPNETCORE_HTTP_PORTS).
ENV ASPNETCORE_ENVIRONMENT=Production \
    DataProtection__KeysPath=/app/keys

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "StavSpendingTracker.Api.dll"]
