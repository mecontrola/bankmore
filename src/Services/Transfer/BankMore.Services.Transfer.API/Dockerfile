# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["BankMore.sln", "./"]
COPY ["src/Services/Transfer/BankMore.Services.Transfer.API/BankMore.Services.Transfer.API.csproj", "src/Services/Transfer/BankMore.Services.Transfer.API/"]
COPY ["src/Services/Transfer/BankMore.Services.Transfer.Domain/BankMore.Services.Transfer.Domain.csproj", "src/Services/Transfer/BankMore.Services.Transfer.Domain/"]
COPY ["src/Services/Transfer/BankMore.Services.Transfer.Infrastructure/BankMore.Services.Transfer.Infrastructure.csproj", "src/Services/Transfer/BankMore.Services.Transfer.Infrastructure/"]
COPY ["src/Shared/BankMore.Shared.Domain/BankMore.Shared.Domain.csproj", "src/Shared/BankMore.Shared.Domain/"]
COPY ["src/Shared/BankMore.Shared.Application/BankMore.Shared.Application.csproj", "src/Shared/BankMore.Shared.Application/"]
COPY ["src/Shared/BankMore.Shared.Infrastructure/BankMore.Shared.Infrastructure.csproj", "src/Shared/BankMore.Shared.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "src/Services/Transfer/BankMore.Services.Transfer.API/BankMore.Services.Transfer.API.csproj"

# Copy source code
COPY . .

# Build the application
WORKDIR "/src/src/Services/Transfer/BankMore.Services.Transfer.API"
RUN dotnet build "BankMore.Services.Transfer.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "BankMore.Services.Transfer.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Create non-root user for security
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

# Copy published application
COPY --from=publish /app/publish .

# Expose port
EXPOSE 5002

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:5002/health || exit 1

# Set entry point
ENTRYPOINT ["dotnet", "BankMore.Services.Transfer.API.dll"]
