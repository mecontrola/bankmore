# Docker Swarm Secrets Creation Script

## Description

This PowerShell script automates the creation of **Docker Swarm secrets** for services such as **Redis, Oracle, and Kafka**.  
It generates secure random passwords and users, ensures secrets are only created if they do not already exist, and avoids accidental overwriting.

---

## Prerequisites

- **Docker** installed and configured  
  - The node must be part of a **Swarm**  
  - Verify with:
    ```powershell
    docker info
    docker node ls
    ```
- **PowerShell 7+** (recommended)
- Appropriate permissions to create **Docker Swarm secrets**

---

## Secrets Generated

| Secret Name       | Description                               | Value / Format                                         |
|------------------|-------------------------------------------|-------------------------------------------------------|
| `REDIS_PASSWORD`  | Redis password                             | 32-byte random Base64 string                          |
| `ORACLE_PASSWORD` | Oracle SYS password                        | 32-byte random Base64 string                          |
| `KAFKA_USERNAME`  | Kafka username                             | Random 12-character string with letters, numbers, symbols |
| `KAFKA_PASSWORD`  | Kafka password                             | 32-byte random Base64 string                          |

> ✅ Existing secrets will **not** be overwritten.

---

## Usage

1. Open **PowerShell** in the directory containing the script
2. Run the script:
    ```powershell
    .\Create-DockerSecrets.ps1
    ```
3. Verify the created secrets:
    ```powershell
    docker secret ls
    ```

### Example Output

```text
🔐 Creating Docker Swarm secrets...
➕ Secret 'REDIS_PASSWORD' created.
➕ Secret 'ORACLE_PASSWORD' created.
➕ Secret 'KAFKA_USERNAME' created.
➕ Secret 'KAFKA_PASSWORD' created.

✅ All secrets were successfully created.
ℹ The values were NOT displayed for security reasons.
