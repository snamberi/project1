# RPG Character System

Open RPGCharacterSystem.csproj in Visual Studio with .NET 8 installed, then press Ctrl+F5. From a terminal in this folder, run `dotnet run`.

## Playing the campaign

Win twice at Ash Trail to reach Sunken Watch. Two victories there unlock the Heartgate. The Husk signals a heavy hit every third turn. The Bell Keeper can heal itself unless you interrupt with a class skill. The Gate Warden strikes hard every other turn. Guarding reduces damage and charges focus, which your class skill spends. Retreating ends the fight and appears in your report.

Register a local profile, then create a hero. At the camp shop you can deposit earned gold onto the hero's guild card, withdraw it, or pay for a potion directly from the card. A victory pays 8, 12 or 16 gold depending on the area. Selling potions pays into the purse.

Save at camp to keep both balances, inventory and battle history together. Each profile has one character slot inside the profiles folder. To carry over an earlier build, put its character.json or character.txt in the working directory, choose Import earlier save after login, then Save at camp. The import leaves the original file in place.

## Following one expedition through the code

| Class topic | Where to look | What it does |
| --- | --- | --- |
| Arrays, loops and methods | Program.SelectFight and Program.Fight | List unlocked areas, repeat turns and validate choices. |
| Abstraction, inheritance and polymorphism | Character and its three subclasses | Fight calls UseSkill on the current hero. Each subclass supplies its own damage calculation. |
| Encapsulation | Character.DrinkPotion | Checks inventory and health before changing either. |
| Generic collections | Campaign.History | Stores BattleResult entries in a typed list and exposes a read-only view. |
| Non-generic collections | Program.Fight | A Queue retains the last three exchanges to replay after defeat. |
| Delegates and events | BattleHandler and Campaign.BattleFinished | Record publishes a finished battle. The camp subscribes to display unlocks and victories. |
| LINQ | Campaign.Report | Groups attempts by area, filters wins and orders them by turn count to find the fastest victory. |
| JSON and asynchronous methods | SaveFile.Write and SaveFile.Read | Await serialization and deserialization of hero stats and battle history. |

For a short class demo, retreat once and then win a fight in the same area. Open the report to see two attempts and a 50% win rate. Save, leave camp and load to show that both attempts survived.
