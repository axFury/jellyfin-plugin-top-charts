# Jellyfin Top Charts

**Netflix charts, inside Jellyfin.**

A community-developed Jellyfin plugin that brings official country-based streaming charts into Jellyfin, starting with the weekly Netflix Top 10.

> This project is not affiliated with, endorsed by, or sponsored by Netflix or Jellyfin.

## Status

**Early development — v0.2.0**

Included:
- Jellyfin plugin identity and persistent configuration.
- Dashboard configuration page for country and cache duration.
- Netflix Tudum weekly country TSV client.
- Dependency-injected chart client and in-memory cache.
- Authenticated API endpoints:
  - `GET /TopCharts/Netflix` — latest chart for the configured country.
  - `GET /TopCharts/Netflix?countryCode=FR` — optional country override.
  - `POST /TopCharts/Netflix/Refresh` — force a fresh download.
- Configurable cache duration (1–72 hours).

Not implemented yet:
- Matching Netflix titles against the Jellyfin library.
- Artwork and metadata enrichment.
- Netflix-style home rows and numbered posters.
- Seerr request integration.
- Native Wholphin / Android TV integration.

This remains an early-development build. Validate it on a test Jellyfin instance before installing it on a production server.

## Requirements

- Jellyfin Server 12.4.x
- .NET 10 SDK to build
- Internet access from the Jellyfin server to `www.netflix.com`

## Netflix data source

The plugin reads Netflix's public dataset:

`https://www.netflix.com/tudum/top10/data/all-weeks-countries.tsv`

The country dataset provides weekly ranks and title names. It does not provide country-level viewing hours or views. The default country is France (`FR`). The API returns the latest available week in the dataset.

## API usage

All endpoints require an authenticated Jellyfin session/API key.

- `GET /TopCharts/Netflix`
- `GET /TopCharts/Netflix?countryCode=FR`
- `POST /TopCharts/Netflix/Refresh`

The API response contains the country code, week, Netflix category, rank, title, season title, and cumulative weeks in the Top 10.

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
- [x] Register the charts client through Jellyfin dependency injection
- [x] Add an in-memory cache with configurable expiration
- [x] Add authenticated API endpoints
- [x] Add dashboard configuration page

### v0.3.0 — Library discovery
- [ ] Match Netflix titles against Jellyfin items
- [ ] Resolve posters and metadata
- [ ] Add Films and Series home sections
- [ ] Add Netflix-style ranks 1–10

### v0.4.0 — Seerr
- [ ] Configure Seerr URL and API credentials securely
- [ ] Check whether a title is already available
- [ ] Add request actions for missing titles
- [ ] Avoid duplicate requests

### v0.5.0 — Client support
- [ ] Validate Jellyfin Web behavior
- [ ] Investigate native Wholphin integration
- [ ] Publish a plugin repository manifest and signed release artifacts

## License

GPL-3.0-only. See [LICENSE](../LICENSE).
