# Lanternreach (working title)

**Status: paused on 2026-12-23 at the owner's request.** Do not continue until asked.

Free-to-play mobile 4X strategy and city-building game, made in Unity. First
milestone: a playable prototype.

## Owner's brief

- The theme was first given as winter, then changed: **not winter**.
- **City building and survival:** manage a small camp around a central furnace
  fueled with coal, which keeps survivors warm and prevents sickness. Assign
  survivors to gather food, wood, coal and iron. Construct buildings on preset slots.
- **4X strategy and combat:** train infantry, lancers and marksmen, which counter
  each other rock-paper-scissors style. Research tech trees for economy and combat.
- **Heroes and idle progression:** recruit heroes of varying rarities with keys,
  upgrade them with shards. Heroes lead troops on the world map and fight
  automatically in an AFK Exploration mode to farm rewards.

## What exists

`Assets/Scripts/Core/` holds a rules engine in plain C#, written before the
detailed loop above arrived. It uses a placeholder misty archipelago theme with a
central lighthouse that burns oil. It covers building slots, resources, storms,
hex-map scouting and expansion, a rival, one troop type, quests, a daily gift and
offline income.

There is no Unity scene, graphics, touch input, interface or saving yet. Nothing
has been opened in Unity. `ProjectVersion.txt` names a provisional Unity 6 version.

Run the checks with the .NET 8 SDK: `dotnet run -c Release --project Tests/Sim`.
On 2026-12-23 all checks passed and a bot won on 200 of 200 maps, but the median
win took 87 minutes. That is too long for a prototype; the lighthouse upgrades
between levels 2 and 4 are the slow stretch.

## Gaps against the brief

- Survivor assignment, warmth and sickness
- Three troop types with counters
- Tech trees
- Heroes, rarities, keys, shards and AFK Exploration

## Questions for when work resumes

1. Which setting replaces winter? A coal furnace that keeps people warm implies
   cold, so it needs a new reason to exist (the placeholder uses light against mist).
2. Is Unity installed, which version, and on Windows or Mac?
3. Which part of the brief belongs in the first playable version?
