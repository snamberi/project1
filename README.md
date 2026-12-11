# RPG Character System

A C# console RPG school project targeting .NET 8.

## Run

```sh
dotnet restore
dotnet run
```

Use `dotnet run -- --plain` for plain terminal output.

Create a Warrior, Mage or Archer, fight enemies, level up and buy equipment. The game saves one character to `character.json` in the working directory. Load or delete it from the main menu. There are no accounts, imports or backups.

Example JSON saves are in `examples/`. To try one, copy it to the working directory as `character.json` while the game is closed (this replaces any existing save).

## Code

- Program.cs: menus and combat
- Character.cs: classes, stats and equipment
- Campaign.cs: areas and battle history
- SaveFile.cs: JSON saving and loading
- ConsoleView.cs and Illustrations.cs: terminal visuals
