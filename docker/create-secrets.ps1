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
# Generate a random Base64 secret
# ----------------------------
function New-RandomSecret {
    param ([int]$Length = 32)
    $bytes = New-Object byte[] $Length
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    return [Convert]::ToBase64String($bytes)
}

# ----------------------------
# Generate a random username
# ----------------------------
function New-RandomUser {
    param ([int]$Length = 12)
    $chars = 'abcdefghijklmnopqrstuvwxyz0123456789.!@#$&+-'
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
$RedisPassword = New-RandomSecret 32
$OracleSysPassword = New-RandomSecret 32
$KafkaUser = "kafka_" + (New-RandomUser 8)
$KafkaPassword = New-RandomSecret 32
$KafkaJaas = @"
KafkaServer {
  org.apache.kafka.common.security.plain.PlainLoginModule required
  username="$KafkaUser"
  password="$KafkaPassword"
  user_$KafkaUser="$KafkaPassword";
};
"@

# ----------------------------
# Save secrets to files
# ----------------------------
$secrets = @{
    "REDIS_PASSWORD"      = $RedisPassword
    "ORACLE_PASSWORD"     = $OracleSysPassword
    "KAFKA_USERNAME"      = $KafkaUser
    "KAFKA_PASSWORD"      = $KafkaPassword
    "KAFKA_JAAS_CONF"     = $KafkaJaas
}

foreach ($key in $secrets.Keys) {
    $path = Join-Path $secretsDir "$key.txt"
    $secrets[$key] | Set-Content -Path $path -Encoding UTF8
    Write-Host "Secret '$key' saved to file '$path'."
}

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
Write-Host "All done. Secret files are ready."
Write-Host "INFO: Docker secrets were created only if '-CreateSecrets' switch was used."
