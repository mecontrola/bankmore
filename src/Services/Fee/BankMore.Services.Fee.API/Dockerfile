FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5003

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/Services/Fee/BankMore.Services.Fee.API/BankMore.Services.Fee.API.csproj", "src/Services/Fee/BankMore.Services.Fee.API/"]
COPY ["src/Services/Fee/BankMore.Services.Fee.Domain/BankMore.Services.Fee.Domain.csproj", "src/Services/Fee/BankMore.Services.Fee.Domain/"]
COPY ["src/Services/Fee/BankMore.Services.Fee.Infrastructure/BankMore.Services.Fee.Infrastructure.csproj", "src/Services/Fee/BankMore.Services.Fee.Infrastructure/"]
COPY ["src/Shared/BankMore.Shared.Domain/BankMore.Shared.Domain.csproj", "src/Shared/BankMore.Shared.Domain/"]
COPY ["src/Shared/BankMore.Shared.Application/BankMore.Shared.Application.csproj", "src/Shared/BankMore.Shared.Application/"]
COPY ["src/Shared/BankMore.Shared.Infrastructure/BankMore.Shared.Infrastructure.csproj", "src/Shared/BankMore.Shared.Infrastructure/"]
RUN dotnet restore "src/Services/Fee/BankMore.Services.Fee.API/BankMore.Services.Fee.API.csproj"
COPY . .
WORKDIR "/src/src/Services/Fee/BankMore.Services.Fee.API"
RUN dotnet build "BankMore.Services.Fee.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BankMore.Services.Fee.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:5003
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:5003/health || exit 1
ENTRYPOINT ["dotnet", "BankMore.Services.Fee.API.dll"]
