# Changelog

A chronological record of all changes, updates, and additions made to this project.

## Logs

### 12/31/2026

Migrated API key storage to `.env`, added programmatic agent profiles with service-wide rate-limit tracking, added cross-platform HID support, and added Docker and OS service configurations.

Changes:

- Replaced JSON API key storage (`api-keys.json`) with `.env` (`EnvApiKeyStoreLoader`), using `GEMINI_GPK`, `GEMINI_GPK_FREE`, `SERPER_GWA`, and `FIRECRAWL_GWA`.
- Added programmatic agent profiles (`budgie`, `parrot`, `maya`) with service-wide per-key rate-limit tracking (`JsonRateLimitStore` with in-memory fallback) and `--profile` / `--await-rate-limit` flags.
- Added cross-platform HID emulation (`IHidBackend`) with `AutoHotkeyHidBackend` on Windows, `YdotoolHidBackend` on Linux (with actionable `/dev/uinput` permission errors), and Docker container detection.
- Added `Dockerfile` (with `HEALTHCHECK`), `docker-compose.yml`, `deploy/swarm-it-api.service` for Linux `systemd`, and Windows Service support in `Swarm.Api`.
- Updated unit tests and `README.md` documentation.
- Updated the target framework to `.NET 11` (`net11.0`) and fixed code style compliance across all projects.
- Renamed all `TetNet` and `GWA` references to `Swarm`, `Swarm It`, and `swarm-it` (including `SERPER_SWARM` and `FIRECRAWL_SWARM`).
