# Hader (حاضر) SaaS — MonsterASP.NET + Vercel Deployment Guide & Rollback Plan

> [!CAUTION]
> **Production Safety Rule:** Never deploy schema changes directly over live data without first exporting a verified database backup and staging the current production binaries for rollback.

---

## 1. Pre-Deployment Security & Backup Checklist

1. **Full Database Backup First (Mandatory)**:
   - Open MonsterASP.NET Control Panel -> **MSSQL -> Backup / Export** and create a timestamped backup (`.bak` / `.bacpac`) **before** applying SaaS migrations or uploading new binaries.
   - Export/save the current live `publish/` folder (binaries + `appsettings.Production.json` + `App_Data/private-files`) locally as a rollback package.
2. **Rotate Shared Credentials**:
   - Rotate any MSSQL passwords, WebDeploy credentials, or Firebase keys that were ever pasted outside secure vaults. Never commit `.publishsettings`, `appsettings.Production.json`, `.env`, or `google-services.json` to Git.
3. **HTTPS / SSL**:
   - Backend enforces `UseHsts()` and `UseHttpsRedirection()` in Production (`https://hadeer.runasp.net`).
   - Vercel automatically serves the React dashboard over HTTPS.

---

## 2. Backend Deployment to MonsterASP.NET

### 2.1 Hosting Pool & Target Framework
- Backend targets **`.NET 9` (`net9.0`)** — verified compatible with your live MonsterASP.NET pool without runtime upgrades.
- Publish framework-dependent Release output (preserving live server `appsettings.Production.json` and `App_Data` via WebDeploy skip rules):
  ```powershell
  dotnet publish backend/src/Hader.Api/Hader.Api.csproj -c Release -o ./publish
  ```

### 2.2 Required Production Environment Variables
Configure via **MonsterASP.NET Control Panel -> Environment Variables** or server-only `appsettings.Production.json` (never committed):

| Key | Example / Notes |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | `Server=...;Database=...;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True;` |
| `Jwt__Issuer` | `Hader.Api` |
| `Jwt__Audience` | `Hader.Mobile` |
| `Jwt__SigningKey` | High-entropy random secret (**>= 32 chars**) |
| `Jwt__AccessTokenMinutes` | `15` |
| `Jwt__RefreshTokenDays` | `14` |
| `Jwt__OnboardingTokenMinutes` | `5` |
| `SeedPlatformAdmin__FullName` | `Hader Platform Owner` |
| `SeedPlatformAdmin__Email` | `superadmin@yourdomain.com` |
| `SeedPlatformAdmin__TemporaryPassword` | Strong temporary password (remove after first Super Admin password change) |
| `Cors__AllowedOrigins__0` | `https://your-hader-web.vercel.app` (exact Vercel production URL; add custom domain at `__1` if used) |
| `Smtp__Host` | Optional SMTP host (if omitted, Super Admin modal displays one-time temporary passwords to copy) |
| `Smtp__Port` | `587` |
| `Smtp__UseSsl` | `true` |
| `Smtp__Username` | Optional SMTP username |
| `Smtp__Password` | Optional SMTP password |
| `Smtp__FromEmail` | `noreply@yourdomain.com` |
| `Smtp__WebPortalUrl` | `https://your-hader-web.vercel.app` |

### 2.3 Additive Database Migrations & Existing Data Mapping
Two additive SaaS migrations are included:
1. `20261230105844_AddMultiTenancySaaSFoundation`:
   - Creates `Companies` & `WebSessions`.
   - Reads your existing company name from `CompanySettings` (`Id = 1`), creates the initial `Active` company row, maps **all existing users, devices, attendance, holidays, leaves, corrections, announcements, notifications, payroll, and audit logs** into that company, promotes existing `Admin` user(s) to `AdminTier = 'Primary'`, removes single-row check constraints, enforces `CK_Users_Role_CompanyId`, and adds multi-tenant composite unique indexes.
2. `20261230111624_AddCompanyRegistrationRequests`:
   - Creates `CompanyRegistrationRequests` for `/register-company`.

Generate and inspect the idempotent SQL script locally before deploying:
```powershell
cd backend
dotnet ef migrations script --idempotent --project src/Hader.Infrastructure --startup-project src/Hader.Api -o migrate-saas.sql
```
On startup (or via `migrate-saas.sql`), EF Core applies pending migrations and `DatabaseSeeder` seeds the `PlatformSuperAdmin` account without touching any existing company data.

---

## 3. React Web Dashboard Deployment to Vercel (`web/`)

1. Push branch `feature/hader-saas-transformation` (or merge to `main` after review).
2. In **Vercel -> Add New Project**, import your GitHub repository `Hader` with:
   - **Framework Preset**: `Vite`
   - **Root Directory**: `web`
   - **Build Command**: `npm run build`
   - **Output Directory**: `dist`
3. Add Vercel Environment Variable:
   - `VITE_API_BASE_URL` = `https://hadeer.runasp.net`
4. `web/vercel.json` is already included to route all client paths (`/login`, `/register-company`, `/platform/*`, `/company/*`) to `/index.html`.
5. Copy the deployed Vercel HTTPS URL (`https://<project>.vercel.app`) and set `Cors__AllowedOrigins__0` on MonsterASP.NET so browser requests from Vercel succeed.

---

## 4. First-Run SaaS Post-Deployment Steps

1. Open `https://<your-vercel-app>.vercel.app/login` and sign in with `SeedPlatformAdmin__Email` + `SeedPlatformAdmin__TemporaryPassword`.
2. Complete the forced password change immediately and remove `SeedPlatformAdmin__TemporaryPassword` from server environment variables.
3. Open **Companies -> Initial Company** in `/platform/companies`:
   - Update official contact email/phone/address.
   - Click **Provision Secondary Admin** to create the company's second administrator account (so both Primary and Secondary Admin accounts exist).
4. Test `https://hadeer.runasp.net/api/health` (`200 {"status":"healthy"}`) and confirm `/swagger` returns `404`.
5. Verify existing mobile users & Company Admins can continue signing in and checking in without re-registering devices.

---

## 5. Rollback Plan

If any issue occurs during backend deployment:
1. Immediately re-deploy the backed-up previous `Release` binaries (`v1.1.2`) to MonsterASP.NET via WebDeploy.
2. Restore the pre-migration `.bak`/`.bacpac` MSSQL backup from Step 1 if schema rollback is required.
3. Re-verify `GET https://hadeer.runasp.net/api/health` returns `200 OK` and test mobile login/attendance.

---

## 6. Verification Checklist (Phase 7 Sign-Off)

- [x] Existing functionality regression tests pass (auth, device registration, biometric challenge verify, geofence check-in/out, history, reports, leaves, corrections, announcements, notifications, payroll).
- [x] Web vs Mobile session & role separation verified (`PlatformSuperAdmin` blocked on mobile & tenant endpoints; `Employee` blocked on web portal; Company `Admin` works on both mobile and web; 2-admin limit enforced).
- [x] Cross-tenant isolation verified across all endpoints + company suspension immediately invalidates active sessions.
- [x] Onboarding flows verified (manual creation, `/register-company` pending submission, duplicate prevention, atomic approval, rejection with reason).
- [x] Super Admin analytics, dashboard KPIs, admin password/device resets, and audit logs verified.
- [x] React `web/` lint & production Vite build verified.
- [x] Flutter `mobile/` analyze & widget/unit test suite verified.
