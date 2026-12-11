using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using static ConsoleView;

// Coordinates profile access, camp menus, shop transactions and expedition combat.
class Program
{
    static readonly Random Dice = new();
    static readonly string[] Roles = { "Warrior", "Mage", "Archer" };
    static readonly string[] RoleDetails =
    {
        "Steady hits and Shield Bash", "Volatile magic and Arc Flare", "Paired arrows and Twin Shot"
    };
    static readonly string[] AreaDetails =
    {
        "Heavy strike every third turn", "Interrupt the healing bell with a skill",
        "Heavy strike every other turn"
    };

    static string ReadText() => (Console.ReadLine() ?? throw new EndOfStreamException()).Trim();

    // Repeat the prompt until the player enters a valid menu number.
    static int Choose(int min, int max, string label = "Choose")
    {
        while (true)
        {
            Prompt(label);
            if (int.TryParse(ReadText(), out int choice) && choice >= min && choice <= max)
                return choice;
            Line($"Enter a number from {min} to {max}.", Ember);
        }
    }

    static bool Confirm(string question, string accept, string cancel = "Cancel")
    {
        Section(question);
        Menu(1, accept);
        Menu(0, cancel);
        return Choose(0, 1) == 1;
    }

    static void ReturnToCamp()
    {
        Console.WriteLine();
        Menu(0, "Return to camp");
        Choose(0, 0);
    }

    // Run the login loop and hold an exclusive profile lock during each session.
    static async Task Main(string[] args)
    {
        Initialize(args);
        string notice = "";
        try
        {
            while (true)
            {
                Screen("RPG CHARACTER SYSTEM", "The road to the Heartgate");
                Art(Illustrations.Gate, Gold);
                if (notice.Length > 0) Line(notice, Ember);
                Menu(1, "Log in", "Continue your adventure");
                Menu(2, "Register", "Create a local profile");
                Menu(0, "Exit");
                int access = Choose(0, 2);
                if (access == 0) return;

                notice = "";
                try
                {
                    Screen(access == 2 ? "REGISTER" : "LOG IN", "Guild profiles", Steel);
                    Prompt("Username");
                    string user = ReadText();
                    Prompt("Password");
                    string folder = Profile.Open(user, ReadPassword(), access == 2);
                    using var session = new FileStream(Path.Combine(folder, "session.lock"),
                        FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                    SaveFile.Folder = folder;
                    await ProfileMenu(user);
                }
                catch (JsonException) { notice = "The JSON save is damaged."; }
                catch (FormatException ex) { notice = ex.Message; }
                catch (UnauthorizedAccessException) { notice = "Access to the save was denied."; }
                catch (IOException ex) when (ex is not EndOfStreamException) { notice = ex.Message; }
            }
        }
        catch (EndOfStreamException) { Line("Input closed.", Dim); }
    }

    // Hide password input in interactive terminals while supporting redirected input.
    static string ReadPassword()
    {
        if (Console.IsInputRedirected) return Console.ReadLine() ?? throw new EndOfStreamException();
        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }
            if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
            else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
        }
    }

    // Manage the profile's single character slot and legacy imports.
    static async Task ProfileMenu(string user)
    {
        string notice = "";
        while (true)
        {
            Screen("GUILD PROFILE", user, Steel);
            Line(SaveFile.Exists() ? "Character save available." : "No character saved on this profile.", Dim);
            if (notice.Length > 0) Line(notice, Gold);
            Section("CHARACTER SLOT");
            Menu(1, "New character");
            Menu(2, "Load character");
            Menu(3, "Delete save");
            Menu(4, "Import earlier save");
            Menu(5, "Recover backup", SaveFile.BackupExists() ? "Available" : "Unavailable");
            Menu(0, "Log out");
            int option = Choose(0, 5);
            if (option == 0) return;
            notice = "";

            if (option == 5)
            {
                if (!SaveFile.BackupExists()) { notice = "No backup available."; continue; }
                if (!Confirm("Recover previous save?", "Recover")) continue;
                var recovered = await SaveFile.Read(backup: true);
                await SaveFile.Write(recovered.Hero, recovered.Campaign);
                await Camp(recovered.Hero, recovered.Campaign, "Backup recovered.");
            }
            else if (option == 4)
            {
                if (!File.Exists("character.json") && !File.Exists("character.txt"))
                {
                    notice = "No earlier save found in the working folder.";
                    continue;
                }
                if (SaveFile.Exists() && !Confirm("Replace existing character?", "Import")) continue;
                var imported = await SaveFile.Read(".");
                await SaveFile.Write(imported.Hero, imported.Campaign);
                await Camp(imported.Hero, imported.Campaign, "Imported and saved.");
            }
            else if (option == 1)
            {
                if (SaveFile.Exists() && !Confirm("Replace existing character?", "Create")) continue;
                var hero = NewCharacter();
                var campaign = new Campaign();
                await SaveFile.Write(hero, campaign);
                await Camp(hero, campaign);
            }
            else if (!SaveFile.Exists()) notice = "No saved character.";
            else if (option == 2)
            {
                var saved = await SaveFile.Read();
                await Camp(saved.Hero, saved.Campaign);
            }
            else if (Confirm("Delete the saved character?", "Delete save"))
            {
                SaveFile.Delete();
                notice = "Save deleted.";
            }
        }
    }

    // Validate the hero name and construct the selected class.
    static Character NewCharacter()
    {
        Screen("CREATE A HERO", "Choose who will stand at the Heartgate");
        Prompt("Character name (1-30 characters)");
        string name = ReadText();
        while (name.Length == 0 || name.Length > 30 || string.IsNullOrWhiteSpace(SafeName(name)))
        {
            Line("Enter a name with 1-30 visible characters.", Ember);
            Prompt("Character name");
            name = ReadText();
        }

        Section("CHOOSE A CLASS");
        for (int i = 0; i < Roles.Length; i++)
            Menu(i + 1, Roles[i], RoleDetails[i], Illustrations.HeroColor(Roles[i]));
        return SaveFile.Create(name, Roles[Choose(1, Roles.Length) - 1]);
    }

    // Main gameplay hub: dispatch actions and persist progress on request.
    static async Task Camp(Character hero, Campaign campaign, string notice = "")
    {
        while (true)
        {
            ConsoleColor roleColor = Illustrations.HeroColor(hero.Role);
            Screen("GUILD CAMP", $"{SafeName(hero.Name)}  /  {hero.Role}  /  Level {hero.Level}", roleColor);
            Duel(Illustrations.Hero(hero.Role), roleColor, Illustrations.Fire, Ember);
            Meter("Health", hero.Health, hero.MaxHealth, Moss);
            if (hero.Level == 100) Line("XP       Maximum level", Steel);
            else Meter("XP", hero.Experience, 20, Steel);
            Line($"Purse {hero.Gold}g  |  Guild card {hero.CardGold}g  |  Potions {hero.Potions}");
            Line($"Weapon +{hero.WeaponDamage} damage | Armor +{hero.ArmorDefense} defense");
            Line(campaign.Objective, Gold);
            if (notice.Length > 0) Line(notice, Gold);

            Section("CAMP ACTIONS");
            Menu(1, "Expeditions", $"Open areas {campaign.OpenAreas}/{Campaign.Areas.Length}");
            Menu(2, "Shop & guild card");
            Menu(3, "Save character");
            Menu(4, "Battle report");
            Menu(0, "Leave camp");
            int option = Choose(0, 4);
            notice = "";

            if (option == 0)
            {
                if (Confirm("Leave camp?", "Leave camp", "Stay")) return;
            }
            else if (option == 1 || option == 2)
            {
                if (option == 1) SelectFight(hero, campaign);
                else Shop(hero);
                try { await SaveFile.Write(hero, campaign); notice = "Progress autosaved."; }
                catch (IOException ex) { notice = "Autosave failed: " + ex.Message; }
                catch (UnauthorizedAccessException) { notice = "Autosave failed: access denied."; }
            }
            else if (option == 4)
            {
                Screen("BATTLE REPORT", $"{SafeName(hero.Name)}  /  Expedition history", Steel);
                campaign.Report();
                ReturnToCamp();
            }
            else
            {
                try
                {
                    await SaveFile.Write(hero, campaign);
                    notice = "Character saved.";
                }
                catch (IOException ex) { notice = ex.Message; }
                catch (UnauthorizedAccessException) { notice = "Cannot write to this folder."; }
            }
        }
    }

    // Route purchases, sales and transfers through validated character methods.
    static void Shop(Character hero)
    {
        string notice = "";
        while (true)
        {
            Screen("GUILD SHOP", "Potions & guild card", Moss);
            Art(Illustrations.Potion, Moss);
            Line($"Purse {hero.Gold}g  |  Guild card {hero.CardGold}g  |  Potions {hero.Potions}/99");
            if (notice.Length > 0) Line(notice, Gold);
            Section("TRANSACTIONS");
            Menu(1, "Buy potion", $"{Character.PotionPrice}g");
            Menu(2, "Sell potion", $"{Character.SalePrice}g");
            Menu(3, "Deposit", "Purse to guild card");
            Menu(4, "Withdraw", "Guild card to purse");
            Menu(5, "Buy weapon");
            Menu(6, "Buy armor");
            Menu(0, "Back to camp");
            int option = Choose(0, 6);
            if (option == 0) return;
            notice = "";

            if (option == 1)
            {
                Section("PAYMENT");
                Menu(1, "Pay with purse", $"{hero.Gold}g available");
                Menu(2, "Pay with guild card", $"{hero.CardGold}g available");
                Menu(0, "Cancel");
                int pay = Choose(0, 2);
                if (pay != 0)
                    notice = hero.BuyPotion(pay == 2) ? "Potion added." : "Check the selected balance and potion limit.";
            }
            else if (option == 2)
            {
                notice = hero.SellPotion() ? "Sold. Gold added to purse." : "Cannot sell a potion.";
            }
            else if (option == 5 || option == 6)
            {
                string item = option == 5 ? "Weapon" : "Armor";
                Menu(1, "Basic " + item, "10g / +2");
                Menu(2, "Iron " + item, "20g / +4");
                Menu(3, "Steel " + item, "30g / +6");
                Menu(0, "Cancel");
                int tier = Choose(0, 3);
                if (tier > 0) notice = hero.BuyEquipment(option == 5, tier) ? "Equipment upgraded." : "Not enough gold or already equipped better gear.";
            }
            else
            {
                int available = option == 3 ? hero.Gold : hero.CardGold;
                Section($"{available}g available. Enter 0 to cancel.");
                int amount = Choose(0, 1000000, "Amount in gold");
                if (amount > 0)
                    notice = hero.Transfer(amount, option == 3) ? "Transfer complete." : "Check the available balance and receiving limit.";
            }
        }
    }

    // Display unlocked expeditions and subscribe to battle progress for this fight.
    static void SelectFight(Character hero, Campaign campaign)
    {
        Screen("EXPEDITION MAP", campaign.Objective, Steel);
        Art(Illustrations.Gate, Dim);
        for (int i = 0; i < Campaign.Areas.Length; i++)
        {
            ConsoleColor color = Illustrations.AreaColor(i);
            if (campaign.Available(i))
                Menu(i + 1, Campaign.Areas[i], $"{Campaign.Enemies[i]} / {AreaDetails[i]}", color);
            else
                Line($"[Locked] {Campaign.Areas[i]}  -  Win twice at {Campaign.Areas[i - 1]}.", Dim);
        }
        Menu(0, "Back to camp");
        int area = Choose(0, campaign.OpenAreas) - 1;
        if (area < 0) return;

        campaign.BattleFinished += campaign.AnnounceProgress;
        try { Fight(hero, campaign, area); }
        finally { campaign.BattleFinished -= campaign.AnnounceProgress; }
    }

    // Guarding builds focus and reduces incoming damage. A class skill costs two focus.
    static void Fight(Character hero, Campaign campaign, int area)
    {
        // Scale enemy health with level while keeping fights within a similar turn range.
        int maxEnemyHealth = 18 + 3 * hero.Level + area * 12;
        int enemyHealth = maxEnemyHealth;
        string enemy = Campaign.Enemies[area];
        int turns = 0;
        int focus = 1;
        Queue recent = new();
        var feedback = new List<string>();
        string notice = "";

        while (hero.Health > 0 && enemyHealth > 0)
        {
            bool heavy = (turns + 1) % (area == 2 ? 2 : 3) == 0;
            bool ringing = area == 1 && (turns + 1) % 4 == 0;
            ConsoleColor enemyColor = Illustrations.AreaColor(area);
            ConsoleColor heroColor = Illustrations.HeroColor(hero.Role);
            Screen(Campaign.Areas[area].ToUpperInvariant(), $"{SafeName(hero.Name)} vs. {enemy}  /  Turn {turns + 1}", enemyColor);
            Duel(Illustrations.Hero(hero.Role), heroColor, Illustrations.Enemy(area), enemyColor);
            Meter("Hero HP", hero.Health, hero.MaxHealth, Moss);
            Meter("Foe HP", enemyHealth, maxEnemyHealth, Ember);
            Meter("Focus", focus, 2, Steel);
            Line($"Potions  {hero.Potions}");

            if (feedback.Count > 0)
            {
                Section("LAST EXCHANGE");
                foreach (string message in feedback) Line(message);
            }
            if (heavy) Line($"Incoming heavy strike from the {enemy}.", Ember);
            if (ringing) Line("Healing bell incoming. Interrupt it with a class skill.", Gold);
            if (notice.Length > 0) Line(notice, Gold);

            Section("YOUR MOVE");
            Menu(1, "Attack");
            Menu(2, "Guard", "+1 focus and reduced damage", Steel);
            Menu(3, hero.Skill, focus == 2 ? "Ready" : "Requires 2 focus", focus == 2 ? heroColor : Dim);
            Menu(4, "Drink potion", "+15 HP", Moss);
            Menu(0, "Retreat");
            int action = Choose(0, 4);
            if (action == 0) break;
            if (action == 3 && focus < 2)
            {
                notice = "Guard to build focus.";
                continue;
            }
            if (action == 4 && !hero.DrinkPotion())
            {
                notice = "Need missing HP and a potion.";
                continue;
            }

            notice = "";
            feedback.Clear();
            turns++;
            int dealt = 0;
            if (action == 1) dealt = hero.Attack(Dice);
            if (action == 2) focus = Math.Min(2, focus + 1);
            if (action == 3)
            {
                focus = 0;
                dealt = hero.UseSkill(Dice);
            }
            if (ringing && action == 3) feedback.Add($"{hero.Skill} interrupts the bell.");
            if (action == 4) feedback.Add($"Potion used. HP before the enemy strike: {hero.Health}.");
            enemyHealth -= dealt;

            int taken = 0;
            if (enemyHealth > 0)
            {
                if (ringing && action != 3)
                {
                    int restored = Math.Min(6, maxEnemyHealth - enemyHealth);
                    enemyHealth += restored;
                    feedback.Add($"The bell restores {restored} enemy HP.");
                }
                // Incoming damage grows more slowly than maximum hero health.
                taken = Dice.Next(3, 7) + area + (hero.Level + 1) / 2;
                if (heavy) taken *= 2;
                if (action == 2) taken /= 3;
                int beforeHit = hero.Health;
                hero.TakeDamage(taken);
                taken = beforeHit - hero.Health;
            }
            string exchange = $"Turn {turns}  |  {dealt} damage dealt  /  {taken} damage taken";
            feedback.Add(exchange);
            recent.Enqueue(exchange);
            if (recent.Count > 3) recent.Dequeue();
        }

        string outcome = enemyHealth <= 0 ? "Victory" : hero.Health == 0 ? "Defeat" : "Retreat";
        ConsoleColor outcomeColor = ResultColor(outcome);
        Screen(outcome.ToUpperInvariant(), Campaign.Areas[area], outcomeColor);
        if (outcome == "Victory")
        {
            int oldLevel = hero.Level;
            int before = hero.Gold;
            hero.Reward(area);
            foreach (string message in feedback) Line(message);
            Line($"Earned {hero.Gold - before} gold" + (oldLevel < 100 ? " and 10 XP." : "."), Gold);
            if (hero.Level > oldLevel) Line($"Level up! You reached level {hero.Level}.", Moss);
        }
        else if (outcome == "Defeat")
        {
            Section("FINAL EXCHANGES");
            foreach (string exchange in recent) Line(exchange);
        }

        campaign.Record(new BattleResult { Area = area, Outcome = outcome, Turns = turns });
        hero.Rest();
        Line("Back at camp, you recover full health.", Dim);
        ReturnToCamp();
    }
}
