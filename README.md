# PayLense (EasyPay) Backend

Backend for **PayLense (EasyPay)**, built with **ASP.NET Core (.NET 10)**, **Entity Framework Core** and **SQL Server**.

The database schema is complete, and the **authentication module** (sign up, email OTP, sign in, 2FA, refresh tokens) is implemented. Other business features (transfers, bills, receipts, etc.) have their tables but no API yet.

---

## Project structure

```
src/
  PayLense.API              Controllers, middleware, Program.cs
  PayLense.Application      DTOs, interfaces, settings, validators
  PayLense.Domain           Entities, enums, exceptions
  PayLense.Infrastructure   DbContext, migrations, services (auth, OTP, tokens, encryption)
tests/
  PayLense.Domain.Tests
docs/
  API_ENDPOINTS.md          Endpoints with request/response bodies
```

---

## Database schema

1. **Users, security, sessions & settings**
   - `AspNetUsers` (`ApplicationUser`, including `IsActive`, `IsDeleted`, `DeletedAt`, `DeletionReason`, `CreatedAt`, `UpdatedAt`)
   - `UserContactMethods`, `AuthenticationChallenges`, `ContactVerificationChallenges`
   - `LoginSessions`, `PhoneChangeRequests`, `EmailChangeRequests`
   - `AppSettings`, `AuditLogs`
   - Auth tables: `OtpCodes`, `RefreshTokens`, `TrustedDevices`

2. **Financial accounts, bank cards & spending limits**
   - `FinancialAccounts`
   - `BankCards` (linked to `FinancialAccounts`, AES-GCM encrypted number, `CardFingerprint`, `CardToken`, `Currency`, `CardStatus`)
   - `SpendingLimits`

3. **Categories, transactions & ledger**
   - `Categories`
   - `Transactions` (with `RowVersion`, `IdempotencyKey` and `CHECK` constraints)
   - `LedgerEntries` (`Debit` / `Credit`)
   - `TransactionStatusHistory`, `TransactionOtps`, `DelayedSends`

4. **Money requests & recurring transfers**
   - `MoneyRequests`, `AutomatedSends`, `AutomatedSendRuns`

5. **Bill splitting & QR bills**
   - `Bills`
   - `BillParticipants` (composite PK: `BillId` + `UserId`)
   - `BillSettlements`

6. **Smart receipts & reports**
   - `Receipts` (with `SuggestedCategoryId` and `AiConfidence`)
   - `ReportSnapshots`

7. **Notifications**
   - `Notifications`, `NotificationPreferences`

8. **Support chatbot & multi-language FAQ**
   - `ChatSessions`, `ChatMessages`
   - `QA_Items`
   - `QA_Translations` (composite PK: `QaId` + `Language`)

Plus the standard ASP.NET Identity tables.

---

## Getting started

### Prerequisites

- .NET 10 SDK
- SQL Server (LocalDB works for development)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

### 1. Configure

Development defaults are in `src/PayLense.API/appsettings.Development.json` (LocalDB connection string, dev-only JWT and encryption keys).

### 2. Create / update the database

**The API does not create or migrate the database on startup.** Run the migration manually from the solution folder:

```bash
dotnet ef database update --project src/PayLense.Infrastructure --startup-project src/PayLense.API
```

Or from Visual Studio's **Package Manager Console** (with `PayLense.Infrastructure` as the Default Project):

```powershell
Update-Database
```

The project has a **single migration**, `InitialCreate`.

### 3. Run

```bash
dotnet run --project src/PayLense.API
```

Swagger is available at `/swagger` in the Development environment only.

---

## Configuration

| Setting | Description |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `Jwt:Key` | JWT signing key, at least 32 characters |
| `Jwt:Issuer` / `Jwt:Audience` | Token issuer and audience |
| `Jwt:AccessTokenMinutes` / `Jwt:RefreshTokenDays` | Token lifetimes (default 30 min / 7 days) |
| `Encryption:Key` | Base64 key used to encrypt card numbers |
| `Otp:Sender` | `Smtp` (send real emails) or `Console` (print the code to the log) |
| `Otp:RequirePhoneVerification` | `true`: phone confirmation is required to sign in |
| `Otp:FixedPhoneCode` | Temporary fixed 6-digit phone code (`123456`). Leave empty once a real SMS provider is added |
| `Email:Host`, `Email:Port`, `Email:EnableSsl` | SMTP server |
| `Email:Username`, `Email:Password` | SMTP credentials |
| `Email:FromEmail`, `Email:FromName` | Sender address and display name |

In **Azure App Service**, set these as environment variables using double underscores, e.g. `Email__Host`, `Email__Password`, `Jwt__Key`, `ConnectionStrings__DefaultConnection`. Never commit secrets to the repository.

---

## Authentication & OTP

- The OTP is a **random 6-digit code**, valid for 5 minutes, with 5 attempts max and a 60-second resend cooldown.
- In **Production**, `Otp:Sender=Smtp` sends the code by email. The app **fails at startup** if `Email:Host` or `Email:FromEmail` is missing.
- In **Development**, `Otp:Sender=Console` prints the code in the console instead of sending an email.
- Phone confirmation is **required**, but there is no SMS provider yet, so the phone code is a **temporary fixed code** (`Otp:FixedPhoneCode`, default `123456`). The email code stays random. Remove `FixedPhoneCode` and add an SMS sender when ready.

Typical flow: `signup` → `verify-email` + `verify-phone` → `signin` → (`signin/verify-2fa` on a new device) → `refresh` → `logout`.

Full request/response details are in [`docs/API_ENDPOINTS.md`](docs/API_ENDPOINTS.md).

---

## Deployment notes

- Deployment is handled by the GitHub Actions workflow in `.github/workflows/` (pushes to `main` deploy to Azure App Service).
- The database is **not** migrated by the app. Apply the migration against the target database before or during deployment:
  ```bash
  dotnet ef database update --connection "<connection string>" --project src/PayLense.Infrastructure --startup-project src/PayLense.API
  ```
- Make sure all required settings from the table above are configured on Azure before deploying.
