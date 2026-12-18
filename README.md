# Maeve App — Battle Symphony Sheet & Roll Companion

A C# WPF (.NET 9) desktop companion built in Visual Studio for **Maeve** (Fracture TTRPG), featuring her Battle Symphony system, signature spells, visual buff stackers, multi-dart Grand Solo roller (`186d6`), and a built-in no-code Attack & Spell Creator.

## Download Executable (Windows x64)

Download the standalone single-file executable from the [**Latest Release (v1.0.0)**](https://github.com/TPL6/Maeve-App/releases/latest):

- **`MaeveBattleSymphony.exe`** — self-contained Windows 10/11 (x64) executable. No `.NET` runtime installation required — just download and double-click to run. Custom attacks and spells auto-save to `maeve_library.json` in the same folder.

## Features

- **Permanent Left Vitals Hub**: Life (HP) with quick steppers and one-click **Harmonic Siphon** heal, Mana with **Force of Will (1 HP = 1 Mana)** toggle, clickable **Dodge** roll, Speed / Attack+ / Save DC, Action Economy pills, **Spy Flute** 8-dart chamber, and **The Composer's Ear** 5-Note Bank (`1d6` roll + once-per-turn action triggers).
- **All-in-One Combat Hub**:
  - Visual stackers for **Buff Flauta com Notas** (`Tempo` +2 Extra Attacks, `Treble` +4d6 Thunder, `Bass` Stunned), **Resonant Quagmire** zone (`21M/2M` Fracture DM Guide or `30M/5M` legacy toggle), **Grand Solo**, and quick Battle Symphony buff chips.
  - Expandable Attacks & Spells list with one-click rolling and a **Multi-Attack Volley Launcher** (`×1`, `×3`, `×5`, `×15 / 186d6` 3-turn Grand Solo barrage, or any custom attack count).
  - Dedicated **Attack Roll & Damage Squares** grid showing each attack's roll, damage, crit highlight (Advantage + 18–20 Fracture Max Dice), and volley totals.
- **Complete Battle Symphony (25 Spells)**: All Tiers 1–5 (Solos, Duets, Trios including auto-rolling **Discord** & **Rewind**, Quartet, and Grand Finale) with search, tier/note filters, and live **Castable Now** highlighting.
- **No-Code Attack & Spell Creator**: Add, edit, duplicate, or delete custom attacks and spells (roll type, damage dice expression parser, crit threshold & rule, range, mana cost, buff scaling) with automatic JSON persistence (`maeve_library.json`).

## Getting Started

### Requirements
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
