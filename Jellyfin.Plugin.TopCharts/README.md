# Jellyfin Top Charts

**Netflix charts, inside Jellyfin.**

Jellyfin plugin bringing official weekly streaming charts into your media library, starting with Netflix Top 10 by country.

- Current first target: France (`FR`)
- License: GNU GPL-3.0-only
- Current status: v0.4.0 development

## Included

- Netflix Tudum weekly country chart data.
- Authenticated API endpoints for chart data and forced refresh.
- Matching of Netflix titles against movies and series visible to the authenticated Jellyfin user.
- Separate movie and TV chart collections with Jellyfin item IDs, years and primary-image URLs.
- Optional Seerr integration to request titles not present in the Jellyfin library.
- Exact title and optional year matching before a request is submitted.
- Duplicate protection for titles already available, pending, processing, partially available or already requested in Seerr.

## Seerr configuration and privacy

Seerr integration is disabled until the server administrator configures it in the Jellyfin plugin settings.

- Enter the Seerr base URL and API key in the plugin configuration page.
- The API key is sent to Seerr only in the `X-Api-Key` HTTP header.
- The URL and key are stored in the local Jellyfin plugin configuration, not in this repository.
- The key field is write-only in the settings page: it is not populated when settings are loaded. Leave it empty to retain the saved key, or select the clear option to remove it.
- Never put a real instance URL or API key in source code, documentation, screenshots, issue reports or commits.
- Use an API key belonging to a Seerr account with permission to submit requests.

The plugin does not include or publish any server-specific Seerr address or credential. The Seerr URL and key are administrator-provided settings.

## API

All endpoints require an authenticated Jellyfin session or API key.

- `GET /TopCharts/Netflix` — raw chart data.
- `POST /TopCharts/Netflix/Refresh` — force a fresh chart download.
- `GET /TopCharts/Netflix/Library` — chart enriched with library availability for the current user.
- `POST /TopCharts/Seerr/Request` — submit a missing title to the configured Seerr instance.

Request body:

```json
{
  "title": "Example title",
  "mediaType": "movie",
  "year": 2025
}
```

Use `tv` for series. The year is optional but recommended to disambiguate remakes or similarly named titles. For TV requests, all seasons are requested. Existing Seerr availability and active requests are checked before creating a request.

## Requirements

- Jellyfin Server 12.4.x
- .NET 10 SDK to build
- Seerr API access for request integration

## Data source

The plugin reads Netflix's public dataset:

`https://www.netflix.com/tudum/top10/data/all-weeks-countries.tsv`

The dataset provides weekly ranks and title names, not country-level viewing hours or views.

## Build

```bash
dotnet restore Jellyfin.Plugin.TopCharts/Jellyfin.Plugin.TopCharts.csproj
dotnet build Jellyfin.Plugin.TopCharts/Jellyfin.Plugin.TopCharts.csproj --configuration Release
./scripts/package.sh
```

## Roadmap

### v0.4.0 — Seerr
- [x] Configure Seerr URL and API key in Jellyfin settings.
- [x] Search Seerr for exact title and media type.
- [x] Match by optional production year.
- [x] Check existing availability and requests before submitting.
- [x] Submit movie or all-season TV requests.
- [ ] Runtime validation against an isolated Seerr and Jellyfin instance.

### v0.5.0 — Client support
- [ ] Validate Jellyfin Web behavior.
- [ ] Investigate native Wholphin integration.
- [ ] Publish a plugin repository manifest and release artifacts.

## License

GNU General Public License v3.0 only. See [LICENSE](../LICENSE).

This project is not affiliated with Netflix, Tudum, Jellyfin or Seerr.
