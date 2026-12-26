# RexCL Motor Pool

> *"Requisition form 27-B approved. Please sign for one (1) tank."*

A host-side BepInEx 5 mod for **Nuclear Option** that lets you buy ground vehicles and ships one at a time from the Contribute screen, instead of only in platoons of four, and give your side's factories orders.

**Author:** RexCL · **Version:** 1.3.0 · **Mod ID:** `rexcl.motorpool`

## Download

Get **`RexCL_MotorPool-1.3.0.zip`** from the [latest release](https://github.com/rexcl25/NO-Motor-Pool/releases/latest).

## Who needs it

**Only the host.** The host's game keeps the list players buy from, so:

- If you join a friend who hosts with the mod, you don't need to install anything.
- If you host and want single vehicles, install it.
- If you have it and join someone else's game, it switches itself off for that match. No need to remove it.

In a match you host, only you see the single units. Other players see the normal list.

## Install

Tested with Nuclear Option Steam build 27635720 (Dec 24, 2026) and BepInEx 5.4.23.4.

1. **Close the game.**
2. **Install BepInEx 5** (skip if you already use BepInEx mods):
   - Download `BepInEx_win_x64_5.4.23.4.zip` from the [BepInEx 5.4.23.4 release](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.4).
   - In Steam, right-click Nuclear Option, then **Manage > Browse local files**. This opens the folder with `NuclearOption.exe`.
   - Extract the zip into that folder, so `winhttp.dll`, `doorstop_config.ini` and a `BepInEx` folder sit next to `NuclearOption.exe`.
   - Start the game once and go to the main menu, then close it. This creates `BepInEx\plugins`.
3. **Install the mod:** extract `RexCL_MotorPool-1.3.0.zip` and copy the `RexCL_MotorPool` folder into `BepInEx\plugins`.
4. Start the game. `BepInEx\LogOutput.log` should contain `RexCL Motor Pool loaded`.

**To remove it:** move the `RexCL_MotorPool` folder out of `BepInEx\plugins`. It changes no game files.

## What it does

- The Ground Forces box keeps the four normal platoons. A second box, **SINGLE UNITS**, opens to its right with your side's ground vehicles one by one: trucks, drones, light and armored vehicles, tanks, artillery and missile launchers, AA guns, SAMs, and radars.
- Each side gets its own vehicles plus the shared ones, following the game's own missions:
  - **Boscali (BDF):** AFV6, AFV8, HLT trucks, HLT Mobile Artillery and TBM, HLT-CRAM, HLT-HEL, LCV45, StratoLance R9 trailer, Type-12
  - **Primeva (PALA):** Linebreaker, every MSV truck (MLRS, ballistic missile, CRAM, LADS, R9, radar), Spearhead
  - **Both:** AeroSentry, FGA-57 Anvil, T9K41 Boltstrike, LCV25 AA and AT, Hexhound GMG and SAM, M12 Jackknife
- Ships come last in the list:
  - **Boscali (BDF):** Annex Class Carrier, Cursor Class LFD, Argus Class Frigate, OTB-31 landing craft
  - **Primeva (PALA):** Hyperion Class Carrier, Dynamo Class Destroyer
  - **Both:** Shard Class Corvette, Surf Class Patrol Boat
- Nuclear launchers are left out by default.
- Bought vehicles roll out of your side's next free vehicle depot, one at a time. With no working depot, they go into the faction's stock, where cargo aircraft can pick them up.
- Missions that switch off donations also switch off the mod.

### Ships

- The game has no shipyard, so a bought ship sails in from a spot where the mission itself puts your side's ships (their start positions and the mission's own respawn points), nearest the map edge first.
- A spot only takes ships up to the size of the ship the mission placed there, so a carrier never turns up in a patrol boat's harbor. A ship only shows in the list when the mission has a spot big enough for it, so most land maps show no ships.
- A spot is skipped while another ship is within 300 m plus the bought ship's length. If every fitting spot is busy, the ship waits and sails as soon as one clears.
- Bought ships are AI ships of your side and head for the mission's objectives like the mission's own ships.
- 21 of the 46 built-in missions have ship spots (checked offline), for example Escalation, Terminal Control, Carrier Duel, Breakout, Cold Front, and Confrontation.

### Factories

- A **FACTORIES** box opens to the left of the Contribute dialog with one row per factory of your side: where it is, what it builds, and when the next one is due.
- Click a factory, then pick its order: the mission's own order, any of your side's ground vehicles (vehicle factories) or any aircraft (aircraft factories), or **Funds**.
- Your side's factories build **twice as fast** as the mission sets (`BuildTime` 0.5).
- A factory keeps its budget when switched: a unit worth twice as much takes twice as long, a cheaper one is quicker (4 times faster at most, 4 times slower at most). Switching starts the new order from zero.
- **Funds:** the factory stops building and pays 75% of the value it would have built in the same time, every 30 seconds, shared out to your side's players. A Type-12 factory the mission set to one tank every 12 minutes builds one every 6 minutes here, or pays about $1.4m a minute on funds.
- Only factories the mission set to build vehicles or aircraft take orders. Nuclear warhead factories are left alone.
- A factory that falls to the enemy goes back to the mission's order and time.
- **Send out from stock, free:** pick a vehicle in your side's stock, including the ones the mission holds back in reserve, and press SEND. It rolls out of the next free depot at no cost.

### Prices and cooldowns

- **Price:** what the game charges for that vehicle inside a platoon (vehicle value plus a full ammo load), **+10%**. Platoons stay the better deal for the full set. Ships: the ship's value **+10%**.
- **Cooldown per vehicle type:** 10 s + 1 s per $1m of cost, **max 30 s** (truck about 10 s, tank about 25 s, radar or any ship 30 s). The game's platoons wait 60 to 180 s.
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
| Factories | `Enabled` | `true` |
| Factories | `BuildTime` | `0.5` (twice as fast; `1` keeps the mission's times) |
| Factories | `KeepBudget`, `FastestRatio`, `SlowestRatio` | `true`, `0.25`, `4` |
| Factories | `FundsShare` | `0.75` |
| Factories | `Excluded` | the two nuclear launchers |
| Ships | `Offer` | `true` (`false` hides every ship) |
| Ships | `Boscali`, `Primeva`, `Shared` | the ship lists above |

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

- **1.3.0:** FACTORIES box: change what your side's factories build or put them on funds, factories twice as fast, and send vehicles out of stock for free.
- **1.2.0:** buy single ships, launched from the mission's own ship spots, map edge first. Box renamed SINGLE UNITS.
- **1.1.1:** switches itself off and hides its box while you're a guest in someone else's game, and says so in the log.
- **1.1.0:** each side only gets its own vehicles plus shared ones (Boscali 29, Primeva 24).
- **1.0.1:** single vehicles moved to their own box beside the dialog. Platoon icons instead of plain map icons.
- **1.0.0:** first version.

## License

MIT. See [LICENSE](LICENSE).
