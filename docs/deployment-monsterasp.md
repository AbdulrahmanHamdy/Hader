# Hader (حاضر) — MonsterASP.NET Deployment Guide & Release Checklist

## 1. Pre-Deployment Security Actions

1. **Rotate Shared Credentials**: Before going live, rotate your MonsterASP.NET MSSQL database password and WebDeploy publishing password in the MonsterASP control panel. Never commit `.publishsettings`, `appsettings.Production.json`, or connection strings to Git.
2. **Enable HTTPS / SSL**:
   - The backend enforces `UseHsts()` and `UseHttpsRedirection()` in Production, and Android/iOS release builds should only communicate over HTTPS.
   - Bind an SSL certificate (MonsterASP SSL or Cloudflare proxy with **Full (Strict)** SSL) so `https://hadeer.runasp.net` (or your custom domain) serves valid TLS.
   - Ensure `X-Forwarded-Proto` / proxy headers are configured if you place Cloudflare in front of MonsterASP.

---

## 2. Backend Deployment to MonsterASP.NET

### 2.1 Hosting Pool & Target Framework
- The backend targets **`.NET 9` (`net9.0`)**.
- In the MonsterASP.NET control panel, verify your site's Application Pool supports **.NET 9 (In-Process)**.
- If the shared hosting pool only provides an older runtime, publish as **self-contained** targeting Windows (`win-x86` or `win-x64` matching your MonsterASP app pool bitness):
  ```powershell
  dotnet publish backend/src/Hader.Api/Hader.Api.csproj -c Release -r win-x86 --self-contained true -o ./publish
  ```
  Otherwise, for framework-dependent deployment:
  ```powershell
  dotnet publish backend/src/Hader.Api/Hader.Api.csproj -c Release -o ./publish
  ```

### 2.2 Required Production Environment Variables
Configure these via **MonsterASP.NET Control Panel → Environment Variables** (or on-server `web.config` `<environmentVariables>` — never committed to source control):

| Key | Example / Notes |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | `Server=...;Database=...;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True;` |
| `Jwt__Issuer` | `Hader.Api` |
| `Jwt__Audience` | `Hader.Mobile` |
| `Jwt__SigningKey` | High-entropy random secret (**at least 32 characters**) |
| `Jwt__AccessTokenMinutes` | `15` |
| `Jwt__RefreshTokenDays` | `14` |
| `Jwt__OnboardingTokenMinutes` | `5` |
| `SeedAdmin__FullName` | `Company Administrator` |
| `SeedAdmin__Email` | `admin@yourcompany.com` |
| `SeedAdmin__TemporaryPassword` | Strong temporary password (remove after first Admin onboarding) |

Generate a cryptographically random `Jwt__SigningKey` in PowerShell:
```powershell
$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Convert]::ToBase64String($bytes)
```

### 2.3 Database Migrations
- On startup (non-Testing environments), `Hader.Api` automatically runs:
  1. `await db.Database.MigrateAsync()`
  2. `await seeder.SeedAsync()` (creates `CompanySettings` row `Id = 1` and the first `Admin` user if none exists)
- Alternatively, if your MonsterASP DB user lacks DDL rights at runtime, generate an idempotent SQL migration script locally and execute it in MonsterASP's SQL WebAdmin / SSMS:
  ```powershell
  cd backend
  dotnet ef migrations script --idempotent --project src/Hader.Infrastructure --startup-project src/Hader.Api -o migrate.sql
  ```

### 2.4 Publishing via WebDeploy
1. Import your `.publishsettings` file in **Visual Studio** (Publish → Import Profile) or use `msdeploy.exe`.
2. Ensure `appsettings.Development.json` and local test artifacts are **not** included in `./publish`.
3. Verify `GET https://<your-domain>/api/health` returns `200 OK` (`{"status":"healthy"}`).
4. Verify `/swagger` returns `404 Not Found` in Production (Swagger is enabled in `Development` only).

### 2.5 First-Run Admin Onboarding
1. Install the Hader mobile app pointing to `https://<your-domain>`.
2. Sign in with `SeedAdmin:Email` + `SeedAdmin:TemporaryPassword`.
3. Complete the forced password change.
4. Register the Admin phone's biometric-bound hardware key.
5. Open **Admin Dashboard → Generate Admin Recovery Codes** and store the 8 one-time codes offline in a secure vault.
6. Remove `SeedAdmin__TemporaryPassword` from the server environment variables.
7. Open **Admin → Settings**, set the office pin on the map, allowed radius (default `100` m), GPS accuracy limit (default `50` m), work hours, grace period, weekend days, holidays, and time zone (`Africa/Cairo`).

---

## 3. Mobile Release Builds (Obfuscated)

### 3.1 Android (Play Store `.aab`)
1. Create a release upload keystore (keep outside Git) and configure `mobile/android/key.properties` + release `signingConfig` in `mobile/android/app/build.gradle.kts`.
2. Build with **both** Dart obfuscation and R8 shrinking/obfuscation (`isMinifyEnabled = true`, `isShrinkResources = true` already configured):
   ```powershell
   cd mobile
   flutter build appbundle --release --obfuscate --split-debug-info=build/symbols/android --dart-define=API_BASE_URL=https://hadeer.runasp.net
   ```
3. Archive `mobile/build/symbols/android` for crash stack-trace de-obfuscation.

### 3.2 iOS (App Store / TestFlight `.ipa`)
1. On macOS with Xcode, set your Apple Developer Team and Bundle ID (`com.hader.app.hader_mobile` or your company ID) in `ios/Runner.xcworkspace`.
2. Verify `NSFaceIDUsageDescription` and `NSLocationWhenInUseUsageDescription` in `ios/Runner/Info.plist`.
3. Build obfuscated IPA:
   ```bash
   cd mobile
   flutter build ipa --release --obfuscate --split-debug-info=build/symbols/ios --dart-define=API_BASE_URL=https://hadeer.runasp.net
   ```

---

## 4. Security Hardening Proposal: Play Integrity & App Attest

To raise assurance against modified APKs/IPAs, rooted/jailbroken devices, and automated API abuse:

1. **Android — Google Play Integrity API**:
   - Before `/api/v1/auth/register-device` (and optionally on `/api/v1/attendance/check-in`), the app requests a Play Integrity token bound to a server-issued `nonce`.
   - The backend verifies the decrypted verdict via Google Play Integrity API (`MEETS_DEVICE_INTEGRITY` or `MEETS_STRONG_INTEGRITY`, `APP_RECOGNIZED` matching your Play signing certificate digest, and matching `nonce`).
2. **iOS — Apple App Attest (`DCAppAttestService`)**:
   - During device registration, the app generates an App Attest key (`generateKey`) and calls `attestKey` with a SHA-256 hash of the server's challenge.
   - The backend verifies the Apple attestation certificate chain and receipt, storing the attested key ID alongside the `Device` record, and verifies `generateAssertion` payloads on sensitive actions.
3. **Additional Recommended Hardening**:
   - **TLS Certificate / Public-Key Pinning** inside `DioClient` for the production domain.
   - **Android Key Attestation** (`setAttestationChallenge` on `KeyGenParameterSpec`) so the server cryptographically verifies the public key was generated inside hardware StrongBox/TEE.

---

## 5. Pre-Release Verification Checklist

- [ ] **HTTPS & HSTS**: HTTP redirects to HTTPS; HSTS header present on API responses; Swagger disabled in Production.
- [ ] **Secrets Hygiene**: `appsettings.json` contains empty placeholders; no secrets or `.publishsettings` in `git status`.
- [ ] **First-Admin Onboarding**: Seeded Admin forced to change temporary password and bind biometric hardware key; 8 recovery codes generated and stored offline.
- [ ] **Biometric Enforcement**: Devices without biometrics or enrolled fingerprints are blocked; changing enrolled biometrics invalidates the key (`BIOMETRIC_KEY_INVALIDATED`) until Admin resets device.
- [ ] **Admin Recovery**: Lost-phone recovery code unlinks old device, revokes old tokens, works once only, and allows new device binding.
- [ ] **Geofence & Spoofing**: Outside-office check-in/out blocked in UI and rejected by server (`422 OUTSIDE_GEOFENCE`); mock GPS rejected (`422 MOCK_LOCATION_DETECTED`); poor GPS accuracy rejected (`422 GPS_ACCURACY_TOO_LOW`).
- [ ] **Edge Cases**: Double-tap check-in prevented; check-out without check-in rejected; previous-day missing check-out flagged for Admin; wrong phone clock ignored; offline check-in blocked.
- [ ] **RBAC & IDOR**: Employees cannot call `/api/v1/admin/*` (`403`) or read another user's records; deactivating a user or resetting a device revokes tokens immediately.
- [ ] **Admin Workflows**: Map picker saves office coordinates; holidays/weekends excluded from absent counts; manual edit enforces reason and writes `AuditLog`; `.xlsx` monthly report exports cleanly.
- [ ] **UI & Accessibility**: Arabic (RTL default) and English (LTR) verified across all screens in both Light and Dark themes.
