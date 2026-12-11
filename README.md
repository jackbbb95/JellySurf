<p align="center">
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/channel-thumb.jpg" alt="JellySurf Banner" width="760" />
</p>

<h1 align="center">JellySurf</h1>

<p align="center">
  <a href="https://jellyfin.org/"><img src="https://img.shields.io/badge/Jellyfin-12.4%2B-00a4dc?style=flat-square" alt="Jellyfin 12.4+" /></a>
  <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10.0-512bd4?style=flat-square" alt=".NET 10" /></a>
  <a href="https://github.com/jackbbb95/JellySurf/releases"><img src="https://img.shields.io/github/v/release/jackbbb95/JellySurf?style=flat-square&color=38a3d8" alt="GitHub Release" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-Apache%202.0-3ae3b8?style=flat-square" alt="License: Apache 2.0" /></a>
</p>

<p align="center">
  <strong>Don't know what to put on?</strong> Flip into a random movie or TV episode at a start-biased timestamp—just like turning on cable and catching something mid-scene, with <strong>full direct play</strong> and <strong>zero Live TV transcoding</strong>.
</p>

---

## Quick Setup (One-Click Install)

1. In Jellyfin, open **Dashboard → Plugins → Repositories** and click **Add**.
2. Set **Repository Name** to `JellySurf` and **Repository URL** to:
   ```text
   https://raw.githubusercontent.com/jackbbb95/JellySurf/main/manifest.json
   ```
3. Open **Dashboard → Plugins → Catalog**, select **JellySurf**, and click **Install**.
4. **Restart Jellyfin**, then run **Dashboard → Scheduled Tasks → Refresh Internet Channels** once so the presets appear right away.

---

## Preset Channels

JellySurf registers a native **JellySurf** channel with 11 ready-to-flip presets, defaulting to **Watched Movies** first for instant comfort rewatches:

<p align="center">
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-watched.jpg" alt="CH 01 - Watched Movies" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-all.jpg" alt="CH 02 - Random Movie" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-unwatched.jpg" alt="CH 03 - Unwatched Movies" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/episodes-all.jpg" alt="CH 04 - Random Episode" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/both-all.jpg" alt="CH 05 - Surf Anything" width="155" />
</p>
<p align="center">
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-comedy.jpg" alt="CH 06 - Surf Comedy" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-action.jpg" alt="CH 07 - Surf Action" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-scifi.jpg" alt="CH 08 - Surf Sci-Fi" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-horror.jpg" alt="CH 09 - Surf Horror" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-thriller.jpg" alt="CH 10 - Surf Thriller" width="155" />
  <img src="Jellyfin.Plugin.JellySurf/Resources/assets/movies-drama.jpg" alt="CH 11 - Surf Drama" width="155" />
</p>

Genre tiles match the genre names in your library metadata (`Science Fiction` or `Sci-Fi` either way). Hide any tile you don't want in the plugin settings.

---

## Highlights & How It Works

- **Works Natively Everywhere**: Appears as a standard Jellyfin channel on **Google TV, Android TV, Apple TV, Roku, iOS, Android, and Web**—no browser extensions, no custom HTML injection, and no Live TV tuner transcoding.
- **Instant Redirect with Direct Play**: Selecting any preset plays a tiny 3-second local trigger and immediately swaps the active session to a randomly picked item from your library at the calculated offset.
- **Per-User Recent History**: Remembers recent picks per user (`RecentHistorySize = 15` by default) so repeated flips stay fresh.
- **Full Dashboard Controls**: Reorder tiles, hide the ones you don't want, set library/genre filters, and test with **Quick Surf** in **Dashboard → Plugins → JellySurf**.

### Start-Biased Jump Curve

Instead of dropping you into the final 10 minutes or credits, JellySurf uses a configurable power curve ($f = u^{\text{bias}}$) clamped to `[MinStartPercent, MaxStartPercent]` and capped by a minimum remaining runtime (`15 min` for movies, `5 min` for episodes).

On a **2-hour (120-minute) movie** with defaults (`BiasExponent = 2.2`, `0%–75%`, `15 min` end buffer):

| Percentile / Metric | Timestamp | % of Runtime |
| --- | --- | --- |
| 25th percentile | `0:04:15` | `3.5%` |
| **Median (50th percentile)** | **`0:19:35`** | **`16.3%`** |
| Average jump | `0:28:07` | `23.4%` |
| 75th percentile | `0:47:49` | `39.8%` |
| Hard ceiling | `1:30:00` | `75.0%` |

---

<details>
<summary><strong>REST API (iOS Shortcuts / Home Assistant / Automations)</strong></summary>

All endpoints except `assets/*.jpg` require standard Jellyfin authentication (`Authorization: MediaBrowser Token="..."` or `X-MediaBrowser-Token`).

- `GET /JellySurf/Options` — Returns effective defaults and user-accessible movie/TV libraries.
- `GET /JellySurf/Sessions` — Returns controllable playback sessions.
- `POST /JellySurf/Pick` — Picks a random item and start offset without starting playback. Optional JSON body:
  ```json
  {
    "mediaType": "Movies",
    "watchFilter": "Watched",
    "libraryIds": [],
    "genres": []
  }
  ```
- `POST /JellySurf/Play` — Picks a random item and dispatches `PlayNow` to `targetSessionId` (or the caller's active session).
- `GET /JellySurf/assets/{name}.jpg` — Serves embedded channel artwork (`channel-thumb` plus one image per preset, e.g. `movies-watched`, `both-all`, `movies-comedy`).

</details>

<details>
<summary><strong>Building from Source, Manual Install & Releasing</strong></summary>

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/) (on macOS with Homebrew keg-only `dotnet@10`, use `/opt/homebrew/opt/dotnet@10/bin/dotnet` or add it to `PATH`)

### Build & Test

```bash
dotnet build -c Release
dotnet test -c Release
```

### Package & Manual Install

```bash
./scripts/package.sh 1.0.0
```

Extract `Jellyfin.Plugin.JellySurf.dll` and `meta.json` from `dist/jellysurf-1.0.0.zip` into `<jellyfin-config>/plugins/JellySurf/`, restart Jellyfin, and run **Refresh Internet Channels**.

### Regenerate Artwork Assets

Requires Google Chrome and `sips` (macOS):

```bash
python3 scripts/generate-assets.py
```

### Publishing a Release

Tagging a version triggers [`.github/workflows/release.yml`](.github/workflows/release.yml) to run tests, package the release zip, create the GitHub Release, and update [`manifest.json`](manifest.json) on `main`:

```bash
git tag v1.0.1
git push origin v1.0.1
```

</details>
