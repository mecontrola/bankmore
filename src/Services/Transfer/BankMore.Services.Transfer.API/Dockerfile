# =============================================================================
# BankMore Current Account Service Dockerfile
# Multi-stage build for .NET 9 application
# =============================================================================

# -----------------------------------------------------------------------------
# Stage 1: Build
# -----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

RUN echo $JWT_SECRET

# Define the NuGet package folder inside the container.
ENV NUGET_PACKAGES=/root/.nuget/packages

# Copy all project files for proper restore
# Shared projects
COPY Shared/BankMore.Shared.Domain/BankMore.Shared.Domain.csproj ./Shared/BankMore.Shared.Domain/
COPY Shared/BankMore.Shared.Application/BankMore.Shared.Application.csproj ./Shared/BankMore.Shared.Application/
COPY Shared/BankMore.Shared.Infrastructure/BankMore.Shared.Infrastructure.csproj ./Shared/BankMore.Shared.Infrastructure/

# Current Account service projects
COPY Services/Transfer/BankMore.Services.Transfer.Domain/BankMore.Services.Transfer.Domain.csproj ./Services/Transfer/BankMore.Services.Transfer.Domain/
COPY Services/Transfer/BankMore.Services.Transfer.Infrastructure/BankMore.Services.Transfer.Infrastructure.csproj ./Services/Transfer/BankMore.Services.Transfer.Infrastructure/
COPY Services/Transfer/BankMore.Services.Transfer.API/BankMore.Services.Transfer.API.csproj ./Services/Transfer/BankMore.Services.Transfer.API/

# Restore dependencies
RUN dotnet restore ./Services/Transfer/BankMore.Services.Transfer.API/BankMore.Services.Transfer.API.csproj

# Copy source code
COPY Shared/ ./Shared/
COPY Services/Transfer/ ./Services/Transfer/

# Build the project
RUN dotnet build ./Services/Transfer/BankMore.Services.Transfer.API/BankMore.Services.Transfer.API.csproj -c Release -o /app/build

# -----------------------------------------------------------------------------
# Stage 2: Publish
# -----------------------------------------------------------------------------
FROM build AS publish
RUN dotnet publish ./Services/Transfer/BankMore.Services.Transfer.API/BankMore.Services.Transfer.API.csproj -c Release -o /app/publish /p:UseAppHost=false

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
ENV ASPNETCORE_URLS=http://+:5002
ENV DOTNET_RUNNING_IN_CONTAINER=true

# Expose port 5002
EXPOSE 5002

# Copy published application from publish stage
COPY --from=publish /app/publish .

# Create directory for SQLite
RUN mkdir -p /app/data

# Change ownership to non-root user
RUN chown -R appuser:appgroup /app

# Switch to non-root user
USER appuser

# Configure health check using the /health endpoint
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl --fail http://localhost:5001/health || exit 1

# Set the entry point
ENTRYPOINT ["dotnet", "BankMore.Services.Transfer.API.dll"]
