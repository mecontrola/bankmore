# Docker Swarm Secrets & .env Creation Script

## Description

This PowerShell script automates the creation of **Docker Swarm secrets** and a **.env file** for services such as **Redis, Oracle, Kafka, JWT, and Audit**.  

It generates **secure random passwords and usernames**, saves them both in a **secrets folder** and in a **.env file** following the BankMore template, ensures Docker secrets are only created if they do not already exist, and avoids accidental overwriting.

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

## Output

1. **Secrets folder (`.\secrets`)**  
   - Each secret is saved in a separate file named `<SECRET_NAME>.txt`
2. **.env file (`.env`)**  
   - Follows the BankMore template with sections for Oracle, Redis, JWT, Kafka, and Audit

---

## Secrets Generated

| Secret Name            | Description                               | Value / Format                                         |
|------------------------|-------------------------------------------|-------------------------------------------------------|
| `REDIS_PASSWORD`        | Redis password                             | 32-character random string                             |
| `ORACLE_PASSWORD`       | Oracle SYS password                        | 32-character random string                             |
| `KAFKA_USERNAME`        | Kafka username                             | Random 12-character string with letters and numbers   |
| `KAFKA_PASSWORD`        | Kafka password                             | 32-character random string                             |
| `JWT_SECRET`            | JWT signing secret                          | 48-character random string                             |
| `AUDIT_SIGNING_SECRET`  | Audit signing secret                        | 48-character random string                             |

> ✅ Existing Docker secrets will **not** be overwritten.

---

## Usage

1. Open **PowerShell** in the directory containing the script  
2. To **create secrets files and .env only** (without Docker Swarm secrets):
    ```powershell
    .\Create-DockerSecrets.ps1
    ```
3. To **create Docker Swarm secrets** as well, use the switch:
    ```powershell
    .\Create-DockerSecrets.ps1 -CreateSecrets
    ```
4. Verify the created secrets:
    ```powershell
    docker secret ls
    ```
5. Check the generated `.env` file:
    ```powershell
    Get-Content .\.env
    ```

---

### Example Output

```text
Creating secrets files...
Secret 'REDIS_PASSWORD' saved to file '.\secrets\REDIS_PASSWORD.txt'.
Secret 'ORACLE_PASSWORD' saved to file '.\secrets\ORACLE_PASSWORD.txt'.
Secret 'JWT_SECRET' saved to file '.\secrets\JWT_SECRET.txt'.
Secret 'KAFKA_USERNAME' saved to file '.\secrets\KAFKA_USERNAME.txt'.
Secret 'KAFKA_PASSWORD' saved to file '.\secrets\KAFKA_PASSWORD.txt'.
Secret 'AUDIT_SIGNING_SECRET' saved to file '.\secrets\AUDIT_SIGNING_SECRET.txt'.
.env file created at '.\.env'.

Creating Docker Swarm secrets...
Secret 'REDIS_PASSWORD' created.
Secret 'ORACLE_PASSWORD' created.
Secret 'JWT_SECRET' created.
Secret 'KAFKA_USERNAME' created.
Secret 'KAFKA_PASSWORD' created.
Secret 'AUDIT_SIGNING_SECRET' created.

All done. Secret files and .env are ready.
ℹ Docker secrets were created only if '-CreateSecrets' switch was used.
