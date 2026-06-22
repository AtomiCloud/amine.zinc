# API Contract

## Auth

- App auth uses Logto.
- `amine.neon` sends a Bearer token to `amine.zinc`.
- `amine.zinc` uses the Logto `sub` claim as `user_id`.
- Current scaffold accepts missing/unsigned tokens as `dev-user` only for mock development.
- Production work must replace this with real Logto JWT validation.

## Endpoints

- `GET /swagger`
- `GET /swagger/v1/swagger.json`
- `GET /health`
- `GET /api/v1/folders`
- `POST /api/v1/notes`
- `GET /api/v1/notes`
- `GET /api/v1/notes/{noteId}`
- `GET /api/v1/notes/{noteId}/segments`
- `POST /api/v1/notes/{noteId}/segments`
- `POST /api/v1/notes/{noteId}/auto-title`
- `POST /api/v1/notes/{noteId}/smart-merge`
- `POST /api/v1/notes/{noteId}/breakdown`
- `PATCH /api/v1/tasks/{taskId}`
- `POST /api/v1/tasks/sync-gcal`

## MVP behavior

- Notes land in `scratch`.
- Auto-title is a mock.
- Smart merge is a mock.
- Breakdown is a mock.
- Google Calendar sync is a mock.
- The contracts are stable enough for `amine.neon` UI work.
