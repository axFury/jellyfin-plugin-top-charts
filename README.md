# Jellyfin Top Charts

**Netflix Top 10, directly on your Jellyfin homepage.**

A Jellyfin 12 plugin that adds weekly Netflix France Top 10 rows for Films and Séries to Jellyfin Web. Titles already in your library open directly in Jellyfin; missing titles can be requested through your locally configured Seerr instance.

- Current development version: `0.6.0`
- Default chart country: France (`FR`)
- License: GPL-3.0-only

## Requirements

- Jellyfin Server 12.x
- Jellyfin Web
- [JavaScript Injector 4.2.0.0 or newer](https://github.com/n00bcodr/Jellyfin-JavaScript-Injector) for automatic homepage integration
- Seerr is optional and is only needed for request buttons and poster artwork for missing titles

## Install from the plugin catalog

Add this third-party repository in Jellyfin:

`https://raw.githubusercontent.com/axFury/jellyfin-plugin-top-charts/main/manifest.json`

Then install **Jellyfin Top Charts** from the catalog. The manifest is updated automatically by the release workflow and contains release checksums.

See [the plugin documentation](Jellyfin.Plugin.TopCharts/README.md) for setup, Seerr privacy details and build instructions.

This project is not affiliated with Netflix, Tudum, Jellyfin, Wholphin or Seerr.
