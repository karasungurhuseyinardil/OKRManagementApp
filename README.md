# OKR Management

[![CI](https://github.com/karasungurhuseyinardil/OKRManagementApp/actions/workflows/ci.yml/badge.svg)](https://github.com/karasungurhuseyinardil/OKRManagementApp/actions/workflows/ci.yml)
[Türkçe](README.tr.md)

A multi-company OKR (Objectives and Key Results) system: company objectives cascade
into department and personal ones, key results are measured in their own units, and
progress rolls up on its own. One ASP.NET Core API serves a React web app and a
Flutter mobile app, in English and Turkish.

**Live demo:** https://okrmanagementsystem.onrender.com. Pick "As a manager" or "As a team
member" on the sign-in page; no password is needed. The free server sleeps when
idle, so the first visit can take about a minute, and the demo buttons appear once
it is awake.

![Dashboard](docs/screenshots/dashboard-charts.png)

| My OKRs | Company OKRs | Organization |
|---|---|---|
| ![My OKRs](docs/screenshots/my-okrs.png) | ![Company OKRs](docs/screenshots/company-okrs.png) | ![Organization tree](docs/screenshots/organization.png) |

## Features

- **Cascading objectives:** company, department and personal objectives with key
  results. A key result can be handed to someone else, whose progress then feeds it
- **Measured key results:** a start, a target and the value today in any unit (48
  hours down to 24), or a plain percentage. Every check-in is kept as history
- **Progress roll-up:** weighted, from key results up to company objectives
- **Periods:** quarterly cycles that can be closed, with unfinished work carried over
- **Dashboard and reports:** trend against plan, health, department and personal
  breakdowns, CSV export
- **Access control:** roles with `Module.Action` permissions. Managers reach only
  their own team: the people below them and the departments they run
- **Several companies in one installation**, each seeing only its own data
- **Accounts:** e-mailed invitations with a daily quota and retries, Excel import,
  password reset, sign-in throttling, audit log
- **Mobile:** every web screen on iOS and Android, except CSV export and Excel import

## Built with

| Layer | Technology |
|---|---|
| API | ASP.NET Core 9, Entity Framework Core 9, FluentValidation, JWT with rotating refresh tokens |
| Database | PostgreSQL in production, SQLite for local development |
| Web | React 19, Vite 7, React Router 7, Recharts |
| Mobile | Flutter, Riverpod |
| Tests and CI | xUnit integration tests on both databases, Vitest, flutter_test, GitHub Actions |
| Hosting | Render (API in Docker, static web), Supabase |

## Architecture

Dependencies point one way, from the API down to the entities.

```
OkrManagement.Api                  controllers, authorization policies, background jobs
└── OkrManagement.Business         rules, validation, messages in both languages
    └── OkrManagement.DataAccess   EF Core context, repositories, SQLite migrations
        └── OkrManagement.Entity   database entities

OkrManagement.DataAccess.Postgres  PostgreSQL migrations
OkrManagement.Core, .Common, .ViewModel   shared infrastructure, constants, DTOs
OkrManagement.Tests                API integration tests
OkrManagement.Web                  React app
okr_mobile                         Flutter app
```

## Running it locally

You need the .NET 9 SDK, Node.js 22 or later, and Flutter for the mobile app.

```bash
# API, on http://localhost:5180
dotnet user-secrets set "JWTAuth:SecretKey" "<at least 32 characters>" --project OkrManagement.Api
dotnet user-secrets set "Seed:Password" "<password of the first accounts>" --project OkrManagement.Api
dotnet run --project OkrManagement.Api

# Optional: four demo companies, and sign-in without a password for two of their people
dotnet user-secrets set "Seed:DemoData" "true" --project OkrManagement.Api
dotnet user-secrets set "Seed:DemoPassword" "<password>" --project OkrManagement.Api
dotnet user-secrets set "Demo:LoginEnabled" "true" --project OkrManagement.Api

# Web, on http://localhost:5173
cd OkrManagement.Web && npm install && npm run dev

# Mobile
cd okr_mobile && flutter pub get && flutter run
```

The database is created and migrated on first start. Sign in as `admin@example.com`
with the `Seed:Password` you chose.

## Tests

```bash
dotnet test OkrManagement.sln        # set OKR_TEST_POSTGRES to run them on PostgreSQL
cd OkrManagement.Web && npm test
cd okr_mobile && flutter test
```

## Deployment

[render.yaml](render.yaml) describes the API and the web app for Render; the database
is a PostgreSQL connection string. Secrets such as the connection string, the seed
passwords and the e-mail key live in Render's environment variables, never in the
repository. If the database is down, the API stays up, says so at `/health`, and
recovers by itself.

To point the mobile app at the live API:

```bash
cd okr_mobile && flutter run --dart-define=API_BASE_URL=https://okr-api-83lt.onrender.com/api/
```

## Demo data

The people, objectives and figures of the [demo companies](docs/demo-data.md) are made
up. Company names are used only to make the demo recognisable: this project is not
affiliated with or endorsed by them, and their names and trademarks belong to their
owners.

## Licence

[MIT](LICENSE)
