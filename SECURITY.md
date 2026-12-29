# Security Policy / Güvenlik Politikası

## Security Architecture

Somnia is designed from the ground up as a **local-first, zero-telemetry** Windows 11 desktop application:

- **Local SQLite Storage:** Personal records live strictly on the user's machine (`%LOCALAPPDATA%\Somnia\somnia.db`).
- **Automatic Pre-Migration Backups:** Before applying any EF Core database migration, Somnia creates a timestamped safety copy of `somnia.db`.
- **Encrypted OAuth Secrets (Opt-In Google Sync):** Optional Google Cloud OAuth 2.0 client secrets and refresh tokens are encrypted at rest via **Windows DPAPI (`DataProtectionScope.CurrentUser`)** under `%LOCALAPPDATA%\Somnia\google-auth\`.
- **No Remote Telemetry or Ad SDKs:** Somnia sends zero analytics, crash telemetry, or tracking pings.

## Reporting a Vulnerability

If you discover a security vulnerability in Somnia, please **do not** disclose it in a public issue before we have had a chance to address it.

Instead, please report it privately via **[GitHub Security Advisories](https://github.com/muhammedsali/Somnia/security/advisories/new)** with:
1. A clear description of the vulnerability and potential impact
2. Steps to reproduce or proof-of-concept details
3. Affected Somnia version and Windows version

We will acknowledge reports promptly and coordinate a fix before public disclosure.
