# =============================================================================
# BankMore Current Account Service Dockerfile
# Multi-stage build for .NET 9 application
# =============================================================================

# -----------------------------------------------------------------------------
# Stage 1: Build
# -----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution file
COPY BankMore.sln ./

# Copy all project files for proper restore
# Shared projects
COPY src/Shared/BankMore.Shared.Domain/BankMore.Shared.Domain.csproj ./src/Shared/BankMore.Shared.Domain/
COPY src/Shared/BankMore.Shared.Application/BankMore.Shared.Application.csproj ./src/Shared/BankMore.Shared.Application/
COPY src/Shared/BankMore.Shared.Infrastructure/BankMore.Shared.Infrastructure.csproj ./src/Shared/BankMore.Shared.Infrastructure/

# Current Account service projects
COPY src/Services/CurrentAccount/BankMore.Services.CurrentAccount.Domain/BankMore.Services.CurrentAccount.Domain.csproj ./src/Services/CurrentAccount/BankMore.Services.CurrentAccount.Domain/
COPY src/Services/CurrentAccount/BankMore.Services.CurrentAccount.Infrastructure/BankMore.Services.CurrentAccount.Infrastructure.csproj ./src/Services/CurrentAccount/BankMore.Services.CurrentAccount.Infrastructure/
COPY src/Services/CurrentAccount/BankMore.Services.CurrentAccount.API/BankMore.Services.CurrentAccount.API.csproj ./src/Services/CurrentAccount/BankMore.Services.CurrentAccount.API/

# Restore dependencies
RUN dotnet restore src/Services/CurrentAccount/BankMore.Services.CurrentAccount.API/BankMore.Services.CurrentAccount.API.csproj

# Copy source code
COPY src/Shared/ ./src/Shared/
COPY src/Services/CurrentAccount/ ./src/Services/CurrentAccount/

# Build the application in Release configuration
WORKDIR /src/src/Services/CurrentAccount/BankMore.Services.CurrentAccount.API
RUN dotnet build -c Release -o /app/build --no-restore

# -----------------------------------------------------------------------------
# Stage 2: Publish
# -----------------------------------------------------------------------------
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish --no-build /p:UseAppHost=false

# -----------------------------------------------------------------------------
# Stage 3: Runtime
# -----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Install curl for health checks (as root before switching user)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Create non-root user for security
RUN groupadd --gid 1000 appgroup \
    && useradd --uid 1000 --gid appgroup --shell /bin/bash --create-home appuser

# Set environment variables
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5001
ENV DOTNET_RUNNING_IN_CONTAINER=true

# Expose port 5001
EXPOSE 5001

# Copy published application from publish stage
COPY --from=publish /app/publish .

# Change ownership to non-root user
RUN chown -R appuser:appgroup /app

# Switch to non-root user
USER appuser

# Configure health check using the /health endpoint
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl --fail http://localhost:5001/health || exit 1

# Set the entry point
ENTRYPOINT ["dotnet", "BankMore.Services.CurrentAccount.API.dll"]
