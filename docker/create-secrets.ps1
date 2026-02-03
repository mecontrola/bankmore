param(
    [switch]$CreateSecrets  # Se passado, cria os secrets no Docker Swarm
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Write-Host "Creating secrets files..."

# Cria a pasta .\secrets se não existir
$secretsDir = ".\secrets"
if (-not (Test-Path $secretsDir)) {
    New-Item -ItemType Directory -Path $secretsDir | Out-Null
}

# ----------------------------
# Generate a random secret
# ----------------------------
function New-RandomSecret {
    param ([int]$Length = 16)
    $chars = 'abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.!@#&+-'
    -join (1..$Length | ForEach-Object { $chars[(Get-Random -Minimum 0 -Maximum $chars.Length)] })
}

# ----------------------------
# Generate a random username
# ----------------------------
function New-RandomUser {
    param ([int]$Length = 12)
    $chars = 'abcdefghijklmnopqrstuvwxyz0123456789'
    -join (1..$Length | ForEach-Object { $chars[(Get-Random -Minimum 0 -Maximum $chars.Length)] })
}

# ----------------------------
# Create Docker secret if it doesn't exist
# ----------------------------
function Create-DockerSecretIfNotExists {
    param ([string]$Name, [string]$Value)

    $existing = docker secret ls --format "{{.Name}}" | ForEach-Object { $_.Trim() } | Where-Object { $_ -eq $Name }

    if ($existing) {
        Write-Host "Secret '$Name' already exists - skipped."
    } else {
        $Value | docker secret create $Name - | Out-Null
        Write-Host "Secret '$Name' created."
    }
}

# ----------------------------
# Generate all secrets
# ----------------------------
$RedisPassword        = New-RandomSecret
$OracleSysPassword    = New-RandomSecret
$JwtSecret            = New-RandomSecret 48
$KafkaUser            = "kafka_" + (New-RandomUser 8)
$KafkaPassword        = New-RandomSecret
$AuditSigningSecret   = New-RandomSecret 48

# ----------------------------
# Save secrets to files
# ----------------------------
$secrets = @{
    "REDIS_PASSWORD"       = $RedisPassword
    "ORACLE_PASSWORD"      = $OracleSysPassword
    "JWT_SECRET"           = $JwtSecret
    "KAFKA_USERNAME"       = $KafkaUser
    "KAFKA_PASSWORD"       = $KafkaPassword
    "AUDIT_SIGNING_SECRET" = $AuditSigningSecret
}

foreach ($key in $secrets.Keys) {
    $path = Join-Path $secretsDir "$key.txt"
    $secrets[$key] | Set-Content -Path $path -Encoding UTF8 -NoNewline
    Write-Host "Secret '$key' saved to file '$path'."
}

# ----------------------------
# Create .env file following template
# ----------------------------
$envFilePath = ".\.env"
$envTemplate = @"
# =============================================================================
# BankMore Docker Compose Environment Variables
# Copy this file to .env and update the values for your environment
# =============================================================================

# Oracle Configuration
ORACLE_PASSWORD=$($secrets["ORACLE_PASSWORD"])

# Redis Configuration
REDIS_PASSWORD=$($secrets["REDIS_PASSWORD"])

# JWT Configuration
JWT_SECRET=$($secrets["JWT_SECRET"])

# Kafka Configuration (for future use)
KAFKA_USERNAME=$($secrets["KAFKA_USERNAME"])
KAFKA_PASSWORD=$($secrets["KAFKA_PASSWORD"])

# Audit Configuration
AUDIT_SIGNING_SECRET=$($secrets["AUDIT_SIGNING_SECRET"])
"@

$envTemplate | Set-Content -Path $envFilePath -Encoding UTF8
Write-Host ".env file created at '$envFilePath'."

# ----------------------------
# Create Docker secrets if -CreateSecrets switch is provided
# ----------------------------
if ($CreateSecrets) {
    Write-Host ""
    Write-Host "Creating Docker Swarm secrets..."
    foreach ($key in $secrets.Keys) {
        Create-DockerSecretIfNotExists -Name $key -Value $secrets[$key]
    }
}

Write-Host ""
Write-Host "All done. Secret files and .env are ready."
Write-Host "INFO: Docker secrets were created only if '-CreateSecrets' switch was used."
