# Jellyfin Top Charts

**Netflix charts, inside Jellyfin.**

Jellyfin plugin bringing official weekly streaming charts into your media library, starting with Netflix Top 10 by country.

- Current first target: France (`FR`)
- License: GNU GPL-3.0-only
- Current status: v0.5.1

## Features

- Netflix Tudum weekly country chart data.
- Separate movie and TV charts with weekly ranks.
- Matching of chart titles against items visible to the authenticated Jellyfin user.
- Jellyfin item IDs, production years and primary image URLs for matched titles.
- A dedicated Netflix Top 10 page for Jellyfin Web with posters, ranks, availability, Watch actions and Seerr request actions.
- Optional Seerr integration configured locally in the Jellyfin plugin settings.
- Optional Wholphin home rows using Wholphin's `CustomEndpoint` row support. Only titles already present in the user's Jellyfin library appear in these native rows.

## Jellyfin Web page

The plugin can register a **Netflix Top 10** menu entry through the companion Plugin Pages plugin.

Requirements:
- Jellyfin 12.x.
- Plugin Pages 3.x.
- File Transformation, required by Plugin Pages for web-client menu injection.

If Plugin Pages is not installed or its registration API is unavailable, the page endpoint remains available at:

`/TopCharts/Pages/Netflix`

The HTML page shell is intentionally accessible without an API token so direct browser navigation and Plugin Pages menu links do not fail with HTTP 401. All data and action endpoints remain authenticated. Each user's chart availability is filtered by their Jellyfin visibility permissions.

## Wholphin integration

The plugin exposes two authenticated endpoints returning Jellyfin `QueryResult<BaseItemDto>` payloads for Wholphin's `CustomEndpoint` home row type:

- `/TopCharts/Wholphin/Movies`
- `/TopCharts/Wholphin/Series`

Install and configure the Wholphin companion server plugin and use a Wholphin client build that supports the `CustomEndpoint` row type. Add rows to its home page YAML:

```yaml
HomeConfig:
  HomePageSettings:
    Rows:
      - type: CustomEndpoint
        title: Netflix Top 10 — Films
        endpoint: /TopCharts/Wholphin/Movies
      - type: CustomEndpoint
        title: Netflix Top 10 — Séries
        endpoint: /TopCharts/Wholphin/Series
```

Wholphin's native row contract represents Jellyfin media items, so these rows show titles already available in the user's library. The Seerr request buttons are provided by the dedicated Jellyfin Web page; arbitrary missing Netflix titles cannot be represented as playable Jellyfin item cards in the current Wholphin row API.

The Wholphin companion plugin is a separate project and currently documents itself as work in progress; check its current compatibility notes before deploying it.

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

All data and action API endpoints require an authenticated Jellyfin session or API key. The page HTML shell is the sole unauthenticated route.

- `GET /TopCharts/Netflix` — raw chart data.
- `POST /TopCharts/Netflix/Refresh` — force a fresh chart download.
- `GET /TopCharts/Netflix/Library` — chart enriched with library availability for the current user.
- `POST /TopCharts/Seerr/Request` — submit a missing title to the configured Seerr instance.
- `GET /TopCharts/Wholphin/Movies` — available Netflix movie titles as Jellyfin DTOs.
- `GET /TopCharts/Wholphin/Series` — available Netflix TV titles as Jellyfin DTOs.
- `GET /TopCharts/Pages/Netflix` — public HTML shell only; its data and action requests require an authenticated Jellyfin session.

Seerr request body:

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
- Optional: Plugin Pages 3.x and File Transformation for the Jellyfin Web menu entry
- Optional: Wholphin companion server plugin and a compatible Wholphin client build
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

### v0.5.0 — Client support
- [x] Dedicated Jellyfin Web Top 10 page with Watch and Seerr request actions.
- [x] Optional registration in the Jellyfin Web navigation menu through Plugin Pages.
- [x] Wholphin-compatible CustomEndpoint rows for available library items.
- [x] Per-user visibility filtering for Web and Wholphin endpoints.
- [ ] Runtime validation on a separate Jellyfin 12 instance.
- [ ] Validate against the exact Wholphin client/companion-plugin build in use.

### v0.5.1 — Authentication fix
- [x] Allow direct navigation to the Jellyfin Web page without an HTTP 401.
- [x] Keep chart, library and Seerr API endpoints authenticated.

## License

GNU General Public License v3.0 only. See [LICENSE](../LICENSE).

This project is not affiliated with Netflix, Tudum, Jellyfin, Wholphin or Seerr.
