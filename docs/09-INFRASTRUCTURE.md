# 09 - Infrastructure and Deployment

[← Back to Index](README.md) | [Previous: Audit](08-AUDIT.md) | [Next: Testing →](10-TESTING.md)

---

## 📑 Table of Contents

1. [Docker Configuration](#docker-configuration)
2. [Environment Variables](#environment-variables)
3. [Docker Compose](#docker-compose)
4. [Health Checks](#health-checks)
5. [Deployment](#deployment)

---

## 🐳 Docker Configuration

### Dockerfile (Multi-stage)

```dockerfile
# Base runtime image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

# Build image
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["BankMore.CurrentAccount.API/BankMore.CurrentAccount.API.csproj", "BankMore.CurrentAccount.API/"]
RUN dotnet restore "BankMore.CurrentAccount.API/BankMore.CurrentAccount.API.csproj"
COPY . .
WORKDIR "/src/BankMore.CurrentAccount.API"
RUN dotnet build "BankMore.CurrentAccount.API.csproj" -c Release -o /app/build

# Publish
FROM build AS publish
RUN dotnet publish "BankMore.CurrentAccount.API.csproj" -c Release -o /app/publish

# Final image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

HEALTHCHECK --interval=30s --timeout=10s --retries=3 --start-period=40s \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "BankMore.CurrentAccount.API.dll"]
```

---

## 🔧 Environment Variables

### .env.example

```bash
# Database
DATABASE_PROVIDER=SQLite
SQLITE_WRITE_CONNECTION=Data Source=/data/bankmore-write.db
SQLITE_READ_CONNECTION=Data Source=/data/bankmore-read.db

# JWT
JWT_SECRET_KEY=your-secret-key-minimum-32-characters-long
JWT_ISSUER=BankMore
JWT_AUDIENCE=BankMore.API
JWT_ACCESS_TOKEN_EXPIRATION_MINUTES=60
JWT_REFRESH_TOKEN_EXPIRATION_DAYS=3

# Redis
REDIS_CONNECTION_STRING=redis:6379
REDIS_INSTANCE_NAME=BankMore:
REDIS_DEFAULT_EXPIRATION_MINUTES=30

# Kafka
KAFKA_BOOTSTRAP_SERVERS=kafka:9092
KAFKA_GROUP_ID=bankmore-currentaccount
KAFKA_TOPIC_TRANSFERS_COMPLETED=transfers-completed
KAFKA_TOPIC_FEES_APPLIED=fees-applied

# CORS
CORS_ALLOWED_ORIGINS=https://bankmore.com.br,https://www.bankmore.com.br

# LGPD
LGPD_DATA_RETENTION_DAYS=1825
LGPD_ANONYMIZATION_ENABLED=true

# Audit
AUDIT_ENABLED=true
AUDIT_RETENTION_DAYS=2555
AUDIT_SIGNING_SECRET=your-audit-signing-secret-key

# Logging
LOG_LEVEL=Information
SEQ_SERVER_URL=http://seq:5341

# Business
FEE_TRANSFER_AMOUNT=2.00
```

---

## 🚀 Docker Compose

```yaml
version: '3.8'

services:
  currentaccount-api:
    build:
      context: ./src/Services/CurrentAccount
      dockerfile: Dockerfile
    container_name: bankmore-currentaccount
    ports:
      - "5001:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - DATABASE_PROVIDER=${DATABASE_PROVIDER}
      - SQLITE_WRITE_CONNECTION=${SQLITE_WRITE_CONNECTION}
      - JWT_SECRET_KEY=${JWT_SECRET_KEY}
      - REDIS_CONNECTION_STRING=redis:6379
      - KAFKA_BOOTSTRAP_SERVERS=kafka:9092
    depends_on:
      - redis
      - kafka
    networks:
      - bankmore-network
    volumes:
      - ./data/currentaccount:/data
    deploy:
      replicas: 2
      resources:
        limits:
          cpus: '0.5'
          memory: 512M
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
      interval: 30s
      timeout: 10s
      retries: 3
      start_period: 40s

  transfer-api:
    build:
      context: ./src/Services/Transfer
      dockerfile: Dockerfile
    container_name: bankmore-transfer
    ports:
      - "5002:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - API_CURRENTACCOUNT_URL=http://currentaccount-api:8080
      - KAFKA_BOOTSTRAP_SERVERS=kafka:9092
    depends_on:
      - currentaccount-api
      - kafka
    networks:
      - bankmore-network
    deploy:
      replicas: 2

  fees-api:
    build:
      context: ./src/Services/Fees
      dockerfile: Dockerfile
    container_name: bankmore-fees
    ports:
      - "5003:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - KAFKA_BOOTSTRAP_SERVERS=kafka:9092
      - FEE_TRANSFER_AMOUNT=2.00
    depends_on:
      - kafka
    networks:
      - bankmore-network

  redis:
    image: redis:7.2-alpine
    container_name: bankmore-redis
    ports:
      - "6379:6379"
    networks:
      - bankmore-network
    volumes:
      - redis-data:/data
    deploy:
      resources:
        limits:
          cpus: '0.25'
          memory: 256M

  zookeeper:
    image: confluentinc/cp-zookeeper:7.5.0
    container_name: bankmore-zookeeper
    environment:
      ZOOKEEPER_CLIENT_PORT: 2181
      ZOOKEEPER_TICK_TIME: 2000
    networks:
      - bankmore-network
    volumes:
      - zookeeper-data:/var/lib/zookeeper/data
      - zookeeper-logs:/var/lib/zookeeper/log

  kafka:
    image: confluentinc/cp-kafka:7.5.0
    container_name: bankmore-kafka
    depends_on:
      - zookeeper
    ports:
      - "9092:9092"
    environment:
      KAFKA_BROKER_ID: 1
      KAFKA_ZOOKEEPER_CONNECT: zookeeper:2181
      KAFKA_ADVERTISED_LISTENERS: PLAINTEXT://kafka:9092
      KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR: 1
    networks:
      - bankmore-network
    volumes:
      - kafka-data:/var/lib/kafka/data

  kafka-ui:
    image: provectuslabs/kafka-ui:latest
    container_name: bankmore-kafka-ui
    depends_on:
      - kafka
    ports:
      - "8080:8080"
    environment:
      KAFKA_CLUSTERS_0_NAME: bankmore
      KAFKA_CLUSTERS_0_BOOTSTRAPSERVERS: kafka:9092
    networks:
      - bankmore-network

networks:
  bankmore-network:
    driver: bridge

volumes:
  redis-data:
  zookeeper-data:
  zookeeper-logs:
  kafka-data:
```

---

## 🏥 Health Checks

### Health Check Endpoint

```csharp
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        
        var response = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration.TotalMilliseconds
            }),
            totalDuration = report.TotalDuration.TotalMilliseconds
        };
        
        await context.Response.WriteAsJsonAsync(response);
    }
});
```

### Health Check Configuration

```csharp
builder.Services.AddHealthChecks()
    .AddSqlite(builder.Configuration.GetConnectionString("WriteConnection"), name: "database")
    .AddRedis(builder.Configuration["Redis:ConnectionString"], name: "redis")
    .AddKafka(new ProducerConfig
    {
        BootstrapServers = builder.Configuration["Kafka:BootstrapServers"]
    }, name: "kafka");
```

---

## 🚢 Deployment

### Commands

```bash
# Build all services
docker-compose build

# Start all services
docker-compose up -d

# View logs
docker-compose logs -f

# Stop all services
docker-compose down

# Remove volumes (clean start)
docker-compose down -v

# Scale service
docker-compose up -d --scale currentaccount-api=3
```

### Deployment Checklist

- [ ] Update .env files for environment
- [ ] Build Docker images
- [ ] Run database migrations
- [ ] Create Kafka topics
- [ ] Verify health checks
- [ ] Run smoke tests
- [ ] Monitor logs
- [ ] Verify metrics

---

[← Back to Index](README.md) | [Previous: Audit](08-AUDIT.md) | [Next: Testing →](10-TESTING.md)