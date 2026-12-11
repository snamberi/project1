# RPG Character System

A C# console RPG school project targeting .NET 8.

## Run

```sh
dotnet restore
dotnet run
```

Use `dotnet run -- --plain` for plain terminal output.

Create a Warrior, Mage or Archer, fight enemies, level up and buy equipment. The game saves one character to `character.txt` in the working directory. Load or delete it from the main menu. There are no accounts, imports or backups.

Example text saves are in `examples/`. To try one, copy it to the working directory as `character.txt` while the game is closed (this replaces any existing save).

## Code

- Program.cs: main menu, character creation and camp
- Models/Character.cs: character classes, stats and equipment
- Gameplay/Campaign.cs: areas and battle history
- Gameplay/Combat.cs: expedition selection and fights
- Gameplay/ShopMenu.cs: shop and guild card
- Data/SaveFile.cs: text saving and loading
- Helpers/InputHelper.cs: input validation and confirmation
- Helpers/ConsoleView.cs: reusable terminal rendering
- UI/Illustrations.cs: ASCII artwork
