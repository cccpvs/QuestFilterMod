# QuestFilterMod

A powerful quest management and random quest generation mod for SPT (Single Player Tarkov).

## Features

- **Quest Filtering** — Sort and filter standard or modded quests by trader, location, and type.
- **Condition Management** — Remove or modify start/finish conditions, override trader assignments.
- **Random Quest Generator** — Generates quests dynamically with configurable types, locations, and reward settings.
- **Linear Quest Chains** — Create multi-stage branching quest chains that unlock progressively.
- **Arena & Temporary Quest Removal** — Filter out arena-specific and temporary quests.
- **Session-Based** — Quests are generated fresh on each server start (no persistent changes to the base quest database).

## Random Quest Types

- **Exploration** — Visit specific zones on a map (optional survival requirement).
- **Delivery / Beacon** — Leave or place items at designated points.
- **Elimination** — Kill specified enemy types (with optional time-of-day and weapon restrictions).
- **Transfer** — Find and hand over specific items.
- **Combo** — Multi-type quests combining several conditions in a single quest.

## Configuration

For full setup instructions, see:
- **README.md** — Basic configuration and quest filtering.
- **RandomQuests/README.md** — Random quest generation settings.

## Notes

- Quests are generated dynamically on each server session. The mod does not modify the base quest database.
- All changes are temporary and reset when the server restarts.

## Feedback

Report bugs, issues, or suggestions in any format. Happy hunting.
