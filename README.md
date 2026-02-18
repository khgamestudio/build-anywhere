# Build Anywhere

A [Stardew Valley](https://www.stardewvalley.net/) mod that lets you till ground, plant crops, and place buildings on non-farm locations.

## Supported Locations

| Location | Default |
|---|---|
| Railroad | Enabled |
| Secret Woods | Enabled |
| Backwoods | Enabled |
| Cindersap Forest | Enabled |
| Calico Desert | Enabled |
| Mountain | Enabled |
| Bug Land | Disabled |

Each location can be toggled individually via the config file or [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098).

## Requirements

- Stardew Valley 1.6+
- [SMAPI](https://smapi.io/) 4.0.0+
- [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) (optional, for in-game config UI)

## Installation

1. Install SMAPI.
2. Download the latest release and extract it into your `Mods` folder.
3. Launch the game through SMAPI.

## Configuration

Edit `config.json` in the mod folder, or use Generic Mod Config Menu in-game.

```json
{
  "EnableRailroad": true,
  "EnableWoods": true,
  "EnableBackwoods": true,
  "EnableForest": true,
  "EnableDesert": true,
  "EnableBugLand": false,
  "EnableMountain": true
}
```

## How It Works

Build Anywhere uses [Harmony](https://harmony.pardeike.net/) patches to override tile property checks in supported locations. It marks passable, non-water tiles as diggable and enables building placement, while respecting existing objects, terrain features, and impassable tiles.
