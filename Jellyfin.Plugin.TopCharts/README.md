# Jellyfin Top Charts

**Netflix charts, inside Jellyfin.**

A community-developed Jellyfin plugin that aims to bring official country-based streaming charts into Jellyfin, starting with the weekly Netflix Top 10 for France.

> This project is not affiliated with, endorsed by, or sponsored by Netflix or Jellyfin.

## Status

**Early development — v0.1.0 foundation**

Included in this first source drop:

- Jellyfin plugin identity and configuration model.
- Target framework and Jellyfin package references aligned with Jellyfin Server 12.4.0.
- A Netflix country-chart client that downloads Netflix's published TSV dataset.
- Parsing of the latest available week for a country, including Films and TV categories.

Not implemented yet:

- Jellyfin dashboard configuration page.
- Jellyfin library matching and artwork resolution through TMDb.
- Homepage rows / Netflix-style numbered artwork.
- Seerr request actions.
- Wholphin / Android TV integration.
- Plugin repository manifest and signed release artifacts.

Do not install this early-development build on a production server.

## Requirements

- Jellyfin Server 12.4.x
- .NET 10 SDK to build
- Internet access from the Jellyfin server to `www.netflix.com`

The project references Jellyfin's `12.4.0` packages and targets `net10.0`. Jellyfin's plugin template documentation says package versions should match the server version to avoid a `NotSupported` plugin state.

## Netflix data source

The plugin reads:

`https://www.netflix.com/tudum/top10/data/all-weeks-countries.tsv`

The country dataset provides weekly country ranks and title names. It does **not** provide country-level viewing hours or views. The initial country is `FR`.

Netflix says its Top 10 country lists are updated weekly. The plugin should always display the source week so users can see how recent the chart is.

## Build

```bash
dotnet restore Jellyfin.Plugin.TopCharts/Jellyfin.Plugin.TopCharts.csproj
dotnet build Jellyfin.Plugin.TopCharts/Jellyfin.Plugin.TopCharts.csproj --configuration Release
```

## Planned roadmap

### v0.1.0 — Foundation
- [x] GPL-3.0 project scaffold
- [x] Jellyfin plugin identity
- [x] France as default country
- [x] Netflix weekly country TSV parser

### v0.2.0 — Jellyfin integration
- [ ] Register the charts client through Jellyfin dependency injection
- [ ] Add a scheduled refresh task and local cache
- [ ] Add authenticated API endpoints
- [ ] Add admin configuration page

### v0.3.0 — Discovery UI
- [ ] Match Netflix titles against Jellyfin items
- [ ] Resolve posters and metadata
- [ ] Add Films and Series home sections
- [ ] Add Netflix-style ranks 1–10

### v0.4.0 — Seerr
- [ ] Configure Seerr URL and API credentials securely
- [ ] Check whether a title is already available
- [ ] Add request links/actions for missing titles
- [ ] Avoid duplicate requests

### v0.5.0 — Clients and release
- [ ] Validate Jellyfin Web behavior
- [ ] Investigate a native Wholphin integration
- [ ] Add CI builds and release packaging
- [ ] Publish a Jellyfin plugin manifest

## License

This project is licensed under the GNU General Public License v3.0 only. See [`LICENSE`](../LICENSE).

## Trademark and data notice

Netflix and Tudum are trademarks of Netflix, Inc. This project uses publicly published chart data for informational purposes and is not an official Netflix product. Jellyfin is a trademark of its respective owners.
