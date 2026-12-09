# Jellyfin Top Charts

**Netflix charts, inside Jellyfin.**

A community-developed Jellyfin plugin that brings official country-based streaming charts into Jellyfin, starting with the weekly Netflix Top 10.

> This project is not affiliated with, endorsed by, or sponsored by Netflix or Jellyfin.

## Status

**Early development — v0.3.0**

Included:
- Jellyfin plugin identity and persistent configuration.
- Netflix Tudum weekly country TSV client and in-memory cache.
- Authenticated API endpoints for the raw chart and forced refresh.
- Matching of Netflix titles against movies and series visible to the authenticated Jellyfin user.
- Separate movie and TV chart collections.
- Jellyfin item IDs, production years, and primary-image URLs for matched titles.
- Accent-insensitive and punctuation-insensitive title matching.

API:
- `GET /TopCharts/Netflix` — raw chart data.
- `POST /TopCharts/Netflix/Refresh` — force a fresh download.
- `GET /TopCharts/Netflix/Library` — movie and TV charts enriched with library availability.
- `GET /TopCharts/Netflix/Library?countryCode=FR` — optional country override.

The library endpoint queries items visible to the authenticated Jellyfin user. Items absent from the library remain in the chart response with `available: false`.

Not implemented yet:
- Native Jellyfin home screen rows. This release exposes enriched chart data through an API; client-side rendering is still required.
- Seerr request integration.
- Native Wholphin / Android TV integration.

## Requirements

- Jellyfin Server 12.4.x
- .NET 10 SDK to build
- Internet access from the Jellyfin server to `www.netflix.com`

## Netflix data source

The plugin reads Netflix's public dataset:

`https://www.netflix.com/tudum/top10/data/all-weeks-countries.tsv`

The dataset provides weekly ranks and title names, not country-level viewing hours or views. The default country is France (`FR`).

## Build

```bash
dotnet restore Jellyfin.Plugin.TopCharts/Jellyfin.Plugin.TopCharts.csproj
dotnet build Jellyfin.Plugin.TopCharts/Jellyfin.Plugin.TopCharts.csproj --configuration Release
./scripts/package.sh
```

## Roadmap

### v0.1.0 — Foundation
- [x] GPL-3.0 project scaffold
- [x] Netflix weekly country TSV parser

### v0.2.0 — Jellyfin integration
- [x] Dependency injection, cache, authenticated chart API and dashboard configuration.

### v0.3.0 — Library discovery
- [x] Match chart titles against movies and series visible to the current user.
- [x] Split movies and TV into separate API collections.
- [x] Return Jellyfin item IDs, years and primary-image URLs.
- [ ] Native home screen rows (requires client-side UI support).

### v0.4.0 — Seerr
- [ ] Configure Seerr URL and API credentials securely.
- [ ] Check whether a title is already available.
- [ ] Add request actions for missing titles.
- [ ] Avoid duplicate requests.

### v0.5.0 — Client support
- [ ] Validate Jellyfin Web behavior.
- [ ] Investigate native Wholphin integration.
- [ ] Publish a plugin repository manifest and release artifacts.

## License

GPL-3.0-only. See [LICENSE](../LICENSE).
