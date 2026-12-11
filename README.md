# Stav Spending Tracker

Log your salary each month, add expenses against it, and see what's left. Browse and sort previous months.

## Projects

| Project | What it holds |
|---|---|
| `StavSpendingTracker.Domain` | Entities, shared DTOs, repository interfaces, business rules (`SpendingService`, `CategoryService`, `SettingsService`). No dependencies. |
| `StavSpendingTracker.DAL` | EF Core + Npgsql `SpendingDbContext` (includes ASP.NET Identity tables), repositories, migrations. |
| `StavSpendingTracker.Api` | ASP.NET Core minimal API, Identity cookie auth, and hosts the UI. |
| `StavSpendingTracker.UI` | Blazor WebAssembly front end (Bootstrap 5). |

The API serves the UI from the same origin, so you deploy and run **one app**.

## How periods work

Logging a salary starts a **pay period** on that date. It runs until the day before the next logged salary.
An expense belongs to whichever period its date falls in. The period containing today is marked *Current*.

## Setup

1. Create a database and user in PostgreSQL:

   ```sql
   CREATE USER spending WITH PASSWORD 'your-password';
   CREATE DATABASE spending_tracker OWNER spending;
   ```

2. Set the connection string. Pick one of these options and keep real passwords out of `appsettings.json`:

   ```bash
   # dev: user-secrets
   dotnet user-secrets set "ConnectionStrings:SpendingTracker" \
     "Host=192.168.1.10;Port=5432;Database=spending_tracker;Username=spending;Password=your-password" \
     --project src/StavSpendingTracker.Api

   # or an environment variable (good for systemd/docker)
   export ConnectionStrings__SpendingTracker="Host=...;Database=spending_tracker;Username=spending;Password=..."
   ```

3. Run it:

   ```bash
   dotnet run --project src/StavSpendingTracker.Api
   ```

   Open http://localhost:5108 and create an account. Migrations run automatically on startup.
   You can turn that off with `Database__MigrateOnStartup=false`. In that case, apply migrations with
   `dotnet ef database update -p src/StavSpendingTracker.DAL -s src/StavSpendingTracker.Api`.

4. Once your account exists, turn off sign-ups with `Auth__AllowRegistration=false`.

## Deploying to the Pi (Docker)

The app ships as one container (API + UI), built on the Pi from source with Docker Compose.

```bash
cp .env.example .env      # first time only: set Database__Password
./deploy.sh               # asks for the Pi's SSH password, then builds and starts the container
```

Open **http://192.168.0.164:5080**.

`deploy.sh` copies the source and `.env` to `~/stav-spending-tracker` on the Pi (SSH host alias `pi`), then runs
`docker compose up -d --build`. Run it again any time to deploy changes.

- **Config** comes from `.env` on the Pi. `.dockerignore` excludes it, so it is never baked into the image.
- **Login cookies** survive restarts: the keys that protect them are stored in the `spending-keys` volume.
- **Port**: the host's 5080 maps to the container's 8080, because Adminer already uses 8080 on the Pi.
- **Database**: the container reaches Postgres through the Pi's LAN IP. Migrations run on startup.

Useful commands on the Pi (`cd ~/stav-spending-tracker`):

```bash
docker compose logs -f        # follow logs
docker compose restart        # restart
docker compose down           # stop (data stays in Postgres)
```

Bootstrap and its icons load from the jsDelivr CDN, so the browser needs internet access.

## API overview

All routes need auth except login and register.

| Method | Route | |
|---|---|---|
| POST | `/api/account/register`, `/api/account/login?useCookies=true`, `/api/account/logout` | Identity |
| GET/PUT | `/api/settings` | pay day, currency symbol |
| GET/POST/PUT/DELETE | `/api/categories[/{id}]` | delete archives a category if it has expenses |
| GET | `/api/periods?sortBy=StartDate\|TotalSpent\|Remaining\|Salary\|CategorySpent&descending=true&categoryId=&year=` | history |
| GET | `/api/periods/current`, `/api/periods/{id}` | summary with category breakdown |
| POST/PUT/DELETE | `/api/periods[/{id}]` | log/edit/delete a salary |
| GET | `/api/periods/{id}/expenses?search=&categoryIds=&minAmount=&maxAmount=&sortBy=Date\|Amount\|Title\|Category&descending=` | filtered expenses |
| POST/PUT/DELETE | `/api/expenses[/{id}]` | |

## Adding a migration

```bash
dotnet ef migrations add <Name> -p src/StavSpendingTracker.DAL -s src/StavSpendingTracker.Api -o Migrations
```
