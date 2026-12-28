# Local setup

## Prerequisites

- .NET 10 SDK
- Node.js 22+
- Docker Compose

## Database

From the repository root:

```bash
docker compose -f infra/docker-compose.yml up -d db
```

## API

```bash
cd src/LinaKids.Api
dotnet restore
```

Create and apply an initial migration:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Set secrets through environment variables (do not commit them):

- `ConnectionStrings__Database`
- `Admin__ApiKey` (use a long random value)
- `Storage__PrivatePath`
- `Cors__Origins__0`

Run:

```bash
dotnet run --urls http://localhost:5080
```

## Web

```bash
cd web
npm install
NEXT_PUBLIC_API_URL=http://localhost:5080 npm run dev
```

Open http://localhost:3000.

## Current implementation boundary

The initial scaffold includes guest order submission, private image storage, a random tracking link, and admin-protected review endpoints. WhatsApp delivery is intentionally a logging adapter until a WhatsApp Business Platform sender, verified business number, approved templates, and secrets are configured. The seller dashboard and admin login are the next implementation milestone; do not expose the API publicly with only the bootstrap API key.
