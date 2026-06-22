# amine.zinc

AtomiCloud backend for `amine`.

Amine reduces the friction of turning messy ideas into concrete plans.

## Stack

- .NET API
- Postgres
- Logto auth
- Google Calendar adapter later
- LLM adapter later

## Current status

- Backend shell is in place.
- API contracts are mocked.
- Database schema is captured as SQL migrations.
- Real Logto JWT validation is not wired yet.
- Real LLM and Google Calendar calls are not wired yet.

## Development

```bash
direnv allow
nix develop
dotnet run --project App/App.csproj
```

## Docs

- [API contract](docs/api-contract.md)
- [Initial migration](db/migrations/001_initial.sql)

## Related repos

- Mobile app: `amine.neon`
- Backend: `amine.zinc`
- Web frontend later: `amine.argon`
