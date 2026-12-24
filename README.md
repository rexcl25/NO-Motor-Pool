# RexCL Motor Pool

> *"Requisition form 27-B approved. Please sign for one (1) tank."*

A host-side BepInEx 5 mod for **Nuclear Option** that lets you buy ground vehicles one at a time from the Contribute screen, instead of only in platoons of four.

**Author:** RexCL · **Version:** 1.1.1 · **Mod ID:** `rexcl.motorpool`

## Download

Get **`RexCL_MotorPool-1.1.1.zip`** from the [latest release](https://github.com/rexcl25/NO-Motor-Pool/releases/latest).

## Who needs it

**Only the host.** The host's game keeps the list players buy from, so:

- If you join a friend who hosts with the mod, you don't need to install anything.
- If you host and want single vehicles, install it.
- If you have it and join someone else's game, it switches itself off for that match. No need to remove it.

In a match you host, only you see the single vehicles. Other players see the normal list.

## Install

Tested with Nuclear Option Steam build 27635720 (Dec 24, 2026) and BepInEx 5.4.23.4.

1. **Close the game.**
2. **Install BepInEx 5** (skip if you already use BepInEx mods):
   - Download `BepInEx_win_x64_5.4.23.4.zip` from the [BepInEx 5.4.23.4 release](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.4).
   - In Steam, right-click Nuclear Option, then **Manage > Browse local files**. This opens the folder with `NuclearOption.exe`.
   - Extract the zip into that folder, so `winhttp.dll`, `doorstop_config.ini` and a `BepInEx` folder sit next to `NuclearOption.exe`.
   - Start the game once and go to the main menu, then close it. This creates `BepInEx\plugins`.
3. **Install the mod:** extract `RexCL_MotorPool-1.1.1.zip` and copy the `RexCL_MotorPool` folder into `BepInEx\plugins`.
4. Start the game. `BepInEx\LogOutput.log` should contain `RexCL Motor Pool loaded`.

**To remove it:** move the `RexCL_MotorPool` folder out of `BepInEx\plugins`. It changes no game files.

## What it does

- The Ground Forces box keeps the four normal platoons. A second box, **SINGLE VEHICLES**, opens to its right with your side's ground vehicles one by one: trucks, drones, light and armored vehicles, tanks, artillery and missile launchers, AA guns, SAMs, and radars.
- Each side gets its own vehicles plus the shared ones, following the game's own missions:
  - **Boscali (BDF):** AFV6, AFV8, HLT trucks, HLT Mobile Artillery and TBM, HLT-CRAM, HLT-HEL, LCV45, StratoLance R9 trailer, Type-12
  - **Primeva (PALA):** Linebreaker, every MSV truck (MLRS, ballistic missile, CRAM, LADS, R9, radar), Spearhead
  - **Both:** AeroSentry, FGA-57 Anvil, T9K41 Boltstrike, LCV25 AA and AT, Hexhound GMG and SAM, M12 Jackknife
- Nuclear launchers are left out by default.
- Bought vehicles roll out of your side's next free vehicle depot, one at a time. With no working depot, they go into the faction's stock, where cargo aircraft can pick them up.
- Missions that switch off donations also switch off the mod.

### Prices and cooldowns

- **Price:** what the game charges for that vehicle inside a platoon (vehicle value plus a full ammo load), **+10%**. Platoons stay the better deal for the full set.
- **Cooldown per vehicle type:** 10 s + 1 s per $1m of cost, **max 30 s** (truck about 10 s, tank about 25 s, radar 30 s). The game's platoons wait 60 to 180 s.
- Buying one vehicle doesn't block other vehicles or platoons.
- The full price list is written to `BepInEx\LogOutput.log` the first time you open the list in a match.

## Settings

`BepInEx\config\rexcl.motorpool.cfg` is created the first time the game runs with the mod. Edit it with the game closed.

| Section | Setting | Default |
|---|---|---|
| General | `Enabled` | `true` |
| Prices | `SingleUnitMarkup` | `1.1` (10% over the platoon rate) |
| Cooldowns | `Seconds`, `ExtraSecondsPerMillion`, `MaxSeconds` | `10`, `1`, `30` |
| Vehicles | `Excluded` | the two nuclear launchers |
| Vehicles | `OwnSideOnly` | `true` (`false` offers every vehicle to both sides) |
| Vehicles | `Boscali`, `Primeva`, `Shared` | the lists above |

A vehicle in none of the lists, such as a new one from a game update, is offered to both sides.

## If a game update breaks it

The mod switches itself off and writes `Switched off after an error` or `Could not hook the game` in `BepInEx\LogOutput.log`. The Contribute screen then works as normal. Open an issue here with that log line.

## Compatibility

- Leaves the faction's four platoons (indexes 0 to 3) untouched, so it never sends a server anything it doesn't know.
- Runs alongside other BepInEx plugins, including NOAutopilot and RexCL Tactical Map.

## Build from source

Needs the .NET SDK. From `src`:

```
dotnet build -c Release -p:GameDir="<path to the Nuclear Option folder>"
```

The DLL lands in `src\bin\Release\netstandard2.1\`. References come from the game's `NuclearOption_Data\Managed` folder and `BepInEx\core`, so none are included here.

## Changes

- **1.1.1:** switches itself off and hides its box while you're a guest in someone else's game, and says so in the log.
- **1.1.0:** each side only gets its own vehicles plus shared ones (Boscali 29, Primeva 24).
- **1.0.1:** single vehicles moved to their own box beside the dialog. Platoon icons instead of plain map icons.
- **1.0.0:** first version.

## License

MIT. See [LICENSE](LICENSE).
