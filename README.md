# JellySurf (`jellyfin-plugin-jellysurf`)

**JellySurf** is a Jellyfin 12.4 (.NET 10) plugin that brings classic **channel surfing** and **random movie / TV episode playback** to your Jellyfin server. Open the native **JellySurf** channel on Google TV, Android TV, Jellyfin Web, or mobile apps (or trigger it via Dashboard Quick Surf / REST API) to drop into a movie or episode at a **start-biased timestamp**—favoring the opening act while still giving you a genuine mid-scene flip.

## Features

- **Native Jellyfin Channel (`IChannel`)**: Exposes a **JellySurf** channel across Google TV, Android TV, Jellyfin Web, and mobile clients with 5 numbered presets (`01 - Surf Watched Movie`, `02 - Surf Random Movie`, `03 - Surf Unwatched Movie`, `04 - Surf Random Episode`, and `05 - Surf Anything`), customizable ordering, and custom broadcast-print poster artwork.
- **Start-Biased Random Timestamps**: Uses a configurable power curve ($f = u^{\text{bias}}$) clamped to `[MinStartPercent, MaxStartPercent]` and capped to ensure a minimum remaining runtime (`MinRemainingMinutesMovies` / `MinRemainingMinutesEpisodes`).
- **3-Way Watch Status Filter**: Supports `All`, `Unwatched`, and `Watched` (great for comfort rewatches).
- **Whole-Second Snapping**: Playback offsets snap cleanly to whole seconds.
- **Per-User Recent History Buffer**: Remembers recent picks per user so you don't land on the same title twice in a row.
- **Dashboard Configuration Page**: Full settings page under **Dashboard → Plugins → JellySurf**, including a live 2-hour movie preview of median and 75th-percentile start times, a **Quick Surf** test button, library/genre filters, and preset order controls.
- **Zero Web HTML/JS Injection**: Uses Jellyfin's native channel, session, and dashboard plugin APIs cleanly without modifying Jellyfin Web HTML responses.

## Project Structure

- `Jellyfin.Plugin.JellySurf/` — Main .NET 10 plugin library
  - `Configuration/` — `PluginConfiguration` and `configPage.html`
  - `Services/` — `StartTimeCalculator` and `JellySurfService`
  - `Api/` — `JellySurfController` and DTO models
  - `Channel/` — `JellySurfChannel`, `JellySurfPresets`, `JellySurfTriggerListener`, and `TriggerMediaProvider`
  - `Resources/` — Embedded `trigger.mp4` and broadcast-print `assets/*.jpg`
- `Jellyfin.Plugin.JellySurf.Tests/` — xUnit tests for `StartTimeCalculator` and `JellySurfPresets`
- `scripts/generate-assets.py` — Reproducible headless Chrome + `sips` generator for channel artwork
- `scripts/package.sh` — Builds Release and packages `dist/jellysurf-1.0.0.zip`

## Building & Testing

Requires the .NET 10 SDK (on macOS with Homebrew keg-only `dotnet@10`, use `/opt/homebrew/opt/dotnet@10/bin/dotnet` or add it to `PATH`).

```bash
# Restore and build the solution
dotnet build -c Release

# Run unit tests
dotnet test -c Release
```

## Packaging

Create a release archive containing `Jellyfin.Plugin.JellySurf.dll` and `meta.json`:

```bash
./scripts/package.sh
```

The zip archive is written to `dist/jellysurf-1.0.0.zip`.

## Installation

1. Build or download `jellysurf-1.0.0.zip`.
2. Extract `Jellyfin.Plugin.JellySurf.dll` and `meta.json` into a `JellySurf` folder inside your Jellyfin server's `plugins` directory (e.g., `/config/plugins/JellySurf/` on Docker or `/var/lib/jellyfin/plugins/JellySurf/` on Linux).
3. Restart Jellyfin.
4. Configure defaults in **Dashboard → Plugins → JellySurf** and run **Dashboard → Scheduled Tasks → Refresh Internet Channels** once if the channel items don't appear immediately.

## API Endpoints

- `GET /JellySurf/Options` — Returns effective defaults and user-accessible movie/TV libraries (authenticated).
- `GET /JellySurf/Sessions` — Returns controllable playback sessions (authenticated).
- `POST /JellySurf/Pick` — Picks a random item and start offset without starting playback (authenticated).
- `POST /JellySurf/Play` — Picks a random item and dispatches `PlayNow` to the target session (authenticated).
- `GET /JellySurf/assets/{name}.jpg` — Serves embedded channel artwork.

## Usage

### Native JellySurf Channel (Google TV, Android TV, Web, Mobile)

1. Open the **JellySurf** channel in any Jellyfin client.
2. Select one of the 5 presets (e.g., `01 - Surf Watched Movie`, `02 - Surf Random Movie`, `04 - Surf Random Episode`).
3. JellySurf intercepts playback of the preset trigger and immediately launches a randomly picked movie or episode at a start-biased timestamp on that device.
4. Reorder the presets or adjust bias/filters anytime in **Dashboard → Plugins → JellySurf** (run **Refresh Internet Channels** after changing preset order).
