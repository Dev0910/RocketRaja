# Rocket Raja leaderboard backend

The review configuration keeps `leaderboardApi` disabled by default. Local tests exercise the score service and Firestore adapter. The Unity Android client uses a separate Firebase anonymous identity for leaderboard enrollment.

## Client contract

Send JSON to the following routes relative to the configured HTTPS endpoint. Every request carries a Firebase anonymous ID token in `Authorization: Bearer …` and an App Check token in `X-Firebase-AppCheck`. The server verifies both and derives the player identity from the ID token.

| Route | Body | Response |
|---|---|---|
| `POST /join` | `membership`, `name`, `score` | `joined` |
| `POST /sync` | `membership`, `score` | `synced` |
| `POST /read` | `membership`, `board` | `rows`, `own`, `bestWeekly`, `bestMonthly`, `previousLeaders`, `board`, `serverNow`, `endsAt` |
| `POST /leave` | `membership` | `left` |

`membership` is a locally persisted 32-character lowercase hexadecimal GUID, generated once per enrollment and reused for all retries. Use a new one after a confirmed leave. Keep at most one enrollment or sync operation in flight. An uncertain leave can retry with the same membership and should pause score uploads until acknowledged.

`score` is the last durably saved `lifetimeEarnings` amount as `{ mantissa, exponent }`. Submit after local save and offline settlement on join, on foreground resume, and every five minutes while connected. The server imports the first total into All-Time and accepts later increases. The public stall name is captured at enrollment. Render it as plain text. This service accepts client-reported totals for casual rankings.

`board` is `allTime`. Older builds can still request `weekly` or `monthly` and receive an empty board with the existing response shape. Each row contains `rank`, `name`, `score`, and `own`. Rank 0 means unranked. Timestamps use Unix milliseconds and `endsAt` is 0 for All-Time. Errors return an HTTP status and an `error` code. Retry timeouts, rate limits, and service errors with backoff. An inactive membership returns 409 and needs a fresh enrollment decision.

`leaderboardPlayers` stores membership, lifetime scores, and per-action rate counters in one server-only document per Firebase identity. The leaderboard query indexes rows with `ranked: true`, which is set for active memberships with a positive score. When upgrading an existing staged dataset, verify that these scores match the old All-Time entries before populating the `ranked` field and retiring the old collections.

## Verification and activation

- Install with `npm ci --ignore-scripts`, then run `npm test` from this directory. Run the integration test from the repository root against a local demo Firestore emulator with `node --test Backend/Leaderboards/firestore.integration.test.mjs`.
- Configure a staging Firebase project with anonymous auth, the Android App Check registration, and the index in `firestore.indexes.json`. Set the staging values for `LEADERBOARD_REGION`, `LEADERBOARD_SERVICE_ACCOUNT`, and `LEADERBOARD_FIREBASE_APP_ID` before enabling the endpoint with `LEADERBOARD_ENABLED`.
- For a staging Android build, use that project's Firebase app configuration and add `Assets/Resources/RocketRajaLeaderboards.json` with `{"endpoint":"https://your-staging-host/leaderboardApi"}`. Home and Statistics still open the leaderboard when the resource is absent, and the popup explains that rankings are unavailable.
- Check two Android installations against staging, then observe rate limits, rejected requests, sync failures, and indexed reads before production activation.
