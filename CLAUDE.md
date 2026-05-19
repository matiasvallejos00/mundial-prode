# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Prode Mundial 2026** is a full-stack tournament prediction system for FIFA World Cup 2026. Users create private tournaments, make match predictions, and compete on leaderboards. The app integrates with api-football.com to sync real-time match data.

- **Type:** Full-stack monorepo (backend + frontend)
- **Backend:** .NET 8 (ASP.NET Core Web API) + SQLite + Entity Framework Core + JWT authentication
- **Frontend:** React 18 + Vite (minimal, ~2 files currently)
- **Deploy:** Docker + Docker Compose
- **Languages in use:** C#, JavaScript/JSX, YAML, PowerShell (utility scripts)

## Build & Development Commands

### Backend (.NET 8)

```bash
# From backend/ directory
dotnet restore                 # Restore NuGet packages
dotnet run                     # Run locally (http://localhost:5000)
dotnet build                   # Build without running
```

**Database:** SQLite (mundial_prode.db created automatically on first run via EF Core migrations in Program.cs)

### Frontend (React + Vite)

```bash
# From frontend/ directory
npm install                    # Install dependencies
npm run dev                    # Dev server with hot reload (http://localhost:3000)
npm run build                  # Production build to dist/
npm run preview                # Preview production build
```

**Proxy:** Vite proxies /api/* to http://localhost:5000 (configured in vite.config.js)

### Docker (Production & Quick Setup)

```bash
# From project root
docker-compose up --build      # Build and start both services
docker-compose down            # Stop services
docker-compose restart backend # Restart only backend (e.g., after config changes)
```

- Backend: http://localhost:5000 (Swagger UI at /swagger)
- Frontend: http://localhost:3000
- Database: Persisted to Docker volume `mundial_prode_db`

### Swagger & API Documentation

Always available in all environments at `http://localhost:5000/swagger`. Supports JWT bearer auth token input in the UI.

## Architecture

### Backend Structure

**Models** (`backend/Models/Models.cs`):
- `User`: Email, username, password hash, avatar, super-user flag, notification preferences
- `Team`: 48 World Cup teams (pre-seeded with groups A-L)
- `Match`: 64 matches (groups + knockout stages) with status tracking (SCHEDULED, LIVE, FINISHED, SUSPENDED)
- `Tournament`: Private tournaments with custom point rules and lock-in time
- `TournamentMember`: User-tournament membership with leaderboard points
- `Prediction`: Per-user, per-match, per-tournament score prediction
- `JoinRequest`: For approval-required tournaments
- `ApiRequestLog`: Tracks api-football.com API quota (100 requests/day)

**Data Context** (`backend/Data/AppDbContext.cs`):
- Entity Framework Core with SQLite
- Unique indexes on User.Email, User.Username, Tournament.Code
- Composite unique indexes for TournamentMember, Prediction, JoinRequest
- Cascading delete for JoinRequest → User/Tournament

**Services** (`backend/Services/Services.cs`):

1. **AuthService**: Register, login, JWT token generation, password hashing (SHA-256 + salt "MundialSalt2026")
2. **MatchService**: CRUD matches, update scores, reschedule, suspend, assign teams to KO placeholders
3. **TournamentService**: Create/join tournaments, leaderboard queries, point calculations, join request approval
4. **PredictionService**: Save predictions, calculate points when match finishes, lock predictions 60+ minutes before match
5. **AdminService**: Super-user only (identified by email in appsettings.json)
6. **EmailService**: SMTP (Gmail) and Resend API support
7. **ApiFootballService**: Sync match fixtures, team logos, results from api-football.com
8. **SeedService**: Pre-seed 48 teams and 64 matches on first boot

**Controllers** (`backend/Controllers/Controllers.cs`):
- `AuthController`: /api/auth/* (register, login, me, notifications)
- `MatchesController`: /api/matches/* (list, get, update result, reschedule, suspend)
- `TournamentsController`: /api/tournaments/* (create, join, leaderboard, settings)
- `PredictionsController`: /api/predictions/* (save, list)
- `TeamsController`: /api/teams
- `AdminController`: /api/admin/* (API-Football sync, debug, super-user only)

All authenticated endpoints require `Authorization: Bearer <JWT_TOKEN>` header.

### Background Services

1. **NotificationBackgroundService**: Sends email 1 hour before each match (configurable)
2. **ApiFootballBackgroundService**: Daily sync at 05:00 UTC, refreshes fixture statuses and results

### Frontend Structure

Currently minimal (2 files):
- `src/main.jsx`: React entry point
- `src/App.jsx`: Single monolithic component (~300 lines of CSS-in-JS + React hooks)
  - Auth state management with localStorage tokens
  - Match browser with filters (stage, group)
  - Prediction input forms with score-entry validation
  - Leaderboard display
  - Tournament switcher

**API Client:** Inline `apiFetch()` wrapper handling JWT auth and error handling.

### Data Flow: Match Prediction → Points

1. User logs in (receives JWT token, stored in localStorage)
2. User selects tournament → `currentTournament` set in state
3. User browses matches filtered by stage/group
4. User enters prediction (home score, away score, KO winner if applicable)
5. On form submit → POST `/api/predictions` with match ID, scores, tournament ID
6. Prediction saved to DB (unique per user+match+tournament)
7. When admin loads match result → PUT `/api/matches/{id}/result` with HomeScore, AwayScore, DecidedBy (for KO ties)
8. **MatchService.UpdateMatchResultAsync** triggers **PredictionService.CalculatePredictionsForMatchAsync**
9. Points calculated per tournament rules:
   - Group stage: 3 pts for exact score, 1 pt for correct result (win/draw/loss)
   - KO stage: 2 pts for correct winner, +3 pts bonus for exact score
10. **TournamentMember.TotalPoints** updated; leaderboard refreshed

### Prediction Locking

- Predictions lock `PredictionLockMinutes` before match start (configurable per tournament, default 60 min)
- Locked predictions cannot be edited; frontend disables input
- Calculated via `(match.ScheduledAt - now) < lockMinutes`

### API-Football Integration

**Purpose:** Fetch real match schedules, team logos, and results instead of hard-coding

**Service:** `ApiFootballService` (backend/Services/ApiFootballService.cs)
- Quota: 100 requests per calendar day (tracked in `ApiRequestLog`)
- Name mapping: API returns English team names; mapped to ISO codes (e.g., "United States" → "USA")
- Flow:
  1. Admin triggers sync (manual via Swagger or /api/admin/sync-fixtures)
  2. Fetches all World Cup 2026 fixtures (1 request)
  3. For each fixture: fetch detailed match data, logos, venue, referee
  4. Updates local Match and Team records
  5. Auto-syncs daily at 05:00 UTC if `ApiFootball:SyncEnabled=true`
  6. When match finishes, auto-fetches result next sync

**Config** (appsettings.json):
```json
"ApiFootball": {
  "ApiKey": "<your-api-football-key>",
  "BaseUrl": "https://v3.football.api-sports.io",
  "WorldCupLeagueId": "1",
  "WorldCupSeason": "2026",
  "DailyRequestLimit": 100,
  "SafeRequestLimit": 85,
  "SyncEnabled": true
}
```

**Manual Sync Scripts:**
- `SyncAPI.ps1`: PowerShell script to trigger sync from command line
- See `API_SETUP.md` for detailed sync instructions and troubleshooting

### Authentication & Authorization

**JWT Scheme:**
- Issued by `AuthService.GenerateToken()`
- Payload: User.Id (NameIdentifier claim), Email
- Key: Configurable via `Jwt:Key` (change before production)
- Expiration: 7 days (hardcoded)

**Super-User:** Identified by email in `appsettings.json` `SuperUsers` array. Example: `["tronkyvallejos21@gmail.com"]`

**Authorization Levels:**
- `[Authorize]`: Any authenticated user
- Super-user check in controller logic: Admin-only endpoints

## Configuration

**Backend Config Files:**
- `appsettings.json`: Default values (committed to repo)
- `appsettings.Development.json`: Local overrides (empty by default)
- `appsettings.Production.json`: Production overrides (must create manually, NOT committed)
- Environment variables override JSON values (used in Docker)

**Key Settings to Know:**
- `Jwt:Key`: Change before production (use 64+ random chars)
- `SuperUsers`: Array of emails with admin access
- `Email:*`: SMTP credentials (Gmail App Password or SendGrid API key)
- `ApiFootball:ApiKey`: api-football.com API key (free tier: 100 requests/day)
- `App:Url`: Used in email links; must point to production domain in production

**Frontend Config:**
- `.env.example`: Template (copy to .env.local for local overrides)
- `VITE_API_URL`: Backend API endpoint (defaults to /api proxy)

## Common Workflows

### Adding a New Match Result

1. Ensure API-Football sync has completed (check `/api/admin/apifootball/usage`)
2. Login as super-user
3. Swagger: PUT `/api/matches/{id}/result`
   - HomeScore, AwayScore (integers)
   - DecidedBy: "HOME" or "AWAY" (only for KO matches decided on penalties)
4. Points auto-calculated for all user predictions in all tournaments

### Creating a Tournament with Custom Rules

1. User logs in
2. Click "Create Tournament"
3. Set name, visibility, point values:
   - Exact score (group): default 3
   - Correct result (group): default 1
   - KO winner: default 2
4. Lock-in time (minutes before match): default 60
5. Approval required: if true, owner reviews join requests
6. Other users join with 6-character tournament code

### Handling API-Football Request Limits

- `DailyRequestLimit` (hard limit): 100/day
- `SafeRequestLimit` (warning threshold): 85/day
- Daily counter resets at midnight UTC
- Check usage: GET `/api/admin/apifootball/usage` (super-user only)
- If limit reached: sync pauses until next day; manual force-sync available

### Debugging Match Status Mismatches

If local match status doesn't match api-football.com:
1. Check `Match.ApiRawStatus` (raw string from API: "NS", "1H", "FT", etc.)
2. Check `Match.LastSyncedAt` (when we last fetched from API)
3. Compare with `Match.Status` (our local state: SCHEDULED, LIVE, FINISHED, SUSPENDED)
4. Manually trigger sync: GET `/api/admin/apifootball/sync-fixtures?force=true`

## Testing & Validation

No automated test suite yet. Manual validation:
1. Register user, login, verify JWT token stored
2. Create tournament, join with code
3. Add predictions for a group match
4. Manually set match result (Swagger or admin panel)
5. Verify leaderboard points updated
6. Test prediction lock (try editing 30 min before match)

**Load Testing Notes:**
- SQLite handles ~50-100 simultaneous writes
- For 500+ concurrent users, migration to PostgreSQL needed (2-3 line changes in Program.cs)

## Common Issues & Solutions

**Issue:** Frontend can't reach backend API
- Check docker-compose is running: `docker-compose ps`
- Check backend is healthy: `curl http://localhost:5000/swagger`
- Frontend proxy config: vite.config.js `/api` → http://localhost:5000

**Issue:** API-Football sync fails with 401 Unauthorized
- Verify API key in appsettings.json
- Check key hasn't been revoked at api-football.com dashboard
- Check daily quota not exceeded (see `/api/admin/apifootball/usage`)

**Issue:** Match results not appearing in leaderboard
- Confirm match status is FINISHED: GET `/api/matches/{id}`
- Check predictions exist for that match: GET `/api/predictions?matchId={id}`
- Verify `Prediction.IsCalculated` is true after result upload
- Manual recalc: (currently no endpoint; would need to add trigger)

**Issue:** Predictions locked prematurely
- Check `PredictionLockMinutes` in tournament settings (Swagger: GET `/api/tournaments/{id}`)
- Verify server time vs. match ScheduledAt time
- If admin changed lock time, predictions already locked won't unlock (by design)

## Language & Localization Notes

- **Backend:** Spanish error messages (email, password validation)
- **Frontend:** Spanish UI labels, English-to-Spanish mapping in ApiFootballService for team names
- **Database:** No locale support yet; designed for Spanish-speaking users initially

## Security Considerations

- Password hashing: SHA-256 + "MundialSalt2026" salt (sufficient for 500-user scale, NOT suitable for 10k+ user production)
- Secrets in appsettings.json: Change before production; use environment variables in Docker
- JWT expiry: 7 days (hardcoded; consider shorter expiry for sensitive tournaments)
- Email exposure: User.Email is required for registration; no username-only login
- Super-user detection: Only by email; no role table (add if role diversity needed later)

## File Locations Reference

- Backend entry point: `backend/Program.cs`
- Database context: `backend/Data/AppDbContext.cs`
- Models: `backend/Models/Models.cs`
- Services: `backend/Services/`
- Controllers: `backend/Controllers/Controllers.cs`
- Frontend entry: `frontend/src/main.jsx`
- App component: `frontend/src/App.jsx`
- Build config: `frontend/vite.config.js`
- Docker Compose: `docker-compose.yml`
- Deploy docs: `PRODUCCION.md`, `API_SETUP.md`
