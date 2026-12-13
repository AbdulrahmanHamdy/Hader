# Hader (حاضر)

Secure company attendance system built with **ASP.NET Core Web API (.NET 9)**, **Entity Framework Core + MSSQL**, and **Flutter (Android & iOS)** with hardware-backed biometric challenge signing and server-authoritative GPS geofencing.

## Repository Layout

- `backend/` — ASP.NET Core Web API (`Hader.Domain`, `Hader.Application`, `Hader.Infrastructure`, `Hader.Api`, `Hader.UnitTests`, `Hader.IntegrationTests`)
- `mobile/` — Flutter mobile client (`Riverpod`, `Dio`, `go_router`, `flutter_secure_storage`, `geolocator`, `flutter_map`, native Android Keystore & iOS Secure Enclave MethodChannels, Arabic RTL + English, Light + Dark themes)
- `docs/` — [MonsterASP.NET Deployment Guide & Release Checklist](docs/deployment-monsterasp.md)

## Quick Start (Local Development)

### Backend
```powershell
cd backend
dotnet user-secrets --project src/Hader.Api set "ConnectionStrings:DefaultConnection" "<mssql-conn>"
dotnet user-secrets --project src/Hader.Api set "Jwt:SigningKey" "<32+-char-secret>"
dotnet user-secrets --project src/Hader.Api set "SeedAdmin:TemporaryPassword" "<temp-password>"
dotnet test
dotnet run --project src/Hader.Api
```

### Mobile
```powershell
cd mobile
flutter pub get
flutter gen-l10n
flutter test
flutter run --dart-define=API_BASE_URL=https://localhost:5001
```
