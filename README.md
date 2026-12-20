# Maeve App — Battle Symphony Sheet & Roll Companion

A C# WPF (.NET 9) desktop companion built in Visual Studio for **Maeve** (Fracture TTRPG), featuring her Battle Symphony system, signature spells, visual buff stackers, 3-turn Grand Solo tracker, armor & saving throws, editable layout, and no-code spell/attack editors.

## Download Executable (Windows x64)

Download the standalone single-file executable from the [**Latest Release (v1.2.0)**](https://github.com/TPL6/Maeve-App/releases/latest):

- **`MaeveBattleSymphony.exe`** — self-contained Windows 10/11 (x64) executable. No `.NET` runtime installation required — just download and double-click to run. Custom attacks, Battle Symphony edits, character stats, armor, and layout automatically save alongside the app (`maeve_library.json`, `maeve_symphony.json`, `maeve_layout.json`).

## Features

- **Editable Visual Layout (`✎ Edit Layout`)**:
  - Reorder any left-panel card (`▲` / `▼`), hide or restore panels, drag live `GridSplitter` bars between columns, or tune **Left Width**, **Attacks Width**, and **Roll Card Width** with sliders (auto-saved to `maeve_layout.json`).
- **Permanent Left Character & Vitals Hub**:
  - **Life (HP) & Armor**: Quick HP steppers, 1-click **Harmonic Siphon** heal, editable **PR / ER / MR %** Armor Reduction (respecting Fracture's 75% cap + *The Fortress* +30% bonus), and a 1-click **Take Mitigated Hit** tool.
  - **Mana & Force of Will**: 1 HP = 1 Mana toggle + Mana Overflow alerts.
  - **Stats, Modifiers, Proficiency & Saving Throws**: Editable `STR / DEX / CON / INT / WIS / CHA`, auto-calculated modifiers, Proficiency Bonus, Save proficiency toggles (`Mod + Prof`), and 1-click Saving Throw & Ability Check rolls.
  - **Combat Stats, Spy Flute Ammo & The Composer's Ear**: Clickable **Dodge** roll, Action/Bonus/Reaction economy, 8-dart Spy Flute chamber with Bonus Action Reload tracking, and the 5-Note Bank (`1d6` roll + once-per-turn triggers).
- **All-in-One Combat Hub**:
  - **4-Card Visual Buffs & 4-Turn Flute Stack Timers**: 4-bar stackers for **Tempo (`+2 Extra Attacks`)**, **Treble (`+4d6 Thunder`)**, and **Bass (`Stunned`)** showing individual remaining turns per stack (`#1: 2t`, `#2: 3t`, `#3: 4t`), plus a unified **Resonant Quagmire** card (Toggle/Cast/Maintain, `Enemy in Zone`, and `21M/2M vs 30M/5M` rule switch).
  - **Proper 3-Turn Grand Solo**: Cast as a Tier 5 Battle Symphony spell; divides into **Solo Turn 1 (Cyan)**, **Solo Turn 2 (Magenta)**, and **Solo Turn 3 (Amber)** with real Spy Flute ammo counting, Bonus Action reloads, per-turn totals, and 1-click detonation.
  - **Attack Roll & Damage Squares**: Explicit **`100% FULL`** vs **`50% BASE`** pills, Crit highlights, and live miss subtraction (clicking **`×`** on any missed roll immediately subtracts from Total Damage, Thunder, Crits, Siphon Heal, and Grand Solo Banked Damage).
- **Editable Battle Symphony (25 Spells + Custom)**:
  - Search, tier/note filters, live **Castable** highlighting, delete/restore safety confirmations, and an inline **Battle Symphony Rule Editor** to edit any spell's notes, mana, tier, action, dice formula, damage type, duration, mechanic, or effect — or create new spells and restore defaults (`maeve_symphony.json`).
- **Editable Skills Table (18 Skills)**:
  - All 18 Fracture/5e skills (`Skills | Mod | Bonus | Proficiency | Roll`) with editable **`No` / `Yes` / `Expertise` (2× Prof)** proficiencies, directly editable custom bonuses (auto-saved to `maeve_layout.json`), Advantage/Disadvantage toggles, and 1-click skill rolling.
- **No-Code Attack & Spell Creator**:
  - Add, edit, copy, or delete custom attacks and spells with a flexible dice formula parser (`4d6`, `2d8+5`, `6d10+6d10`), crit threshold/rule, range, mana cost, and Buff Flauta scaling (`maeve_library.json`).

## Getting Started

### Requirements (Building from Source)
- Windows 10/11
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or Visual Studio 2022 / 2026 with the **.NET desktop development** workload

### Run in Visual Studio
1. Open `MaeveBattleSymphony.sln`.
2. Set `MaeveBattleSymphony` as the startup project.
3. Press **F5** to build and run.

### Build & Test via CLI
```powershell
dotnet build MaeveBattleSymphony.sln
.\MaeveBattleSymphony.Tests\bin\Debug\net9.0-windows\MaeveBattleSymphony.Tests.exe
```
