using System.Threading.Tasks;
using System.Text.Json;
using System.Collections;
using System;
using System.IO;

// Plain console menus share one validated number prompt. End of input exits cleanly.
class Program
{
    static readonly Random Dice = new Random();
    static readonly string[] Roles = { "Warrior", "Mage", "Archer" };

    static string ReadText() => (Console.ReadLine() ?? throw new EndOfStreamException()).Trim();

    static int Choose(string prompt, int min, int max)
    {
        while (true)
        {
            Console.WriteLine(prompt);
            if (int.TryParse(ReadText(), out int choice) && choice >= min && choice <= max)
                return choice;
            Console.WriteLine($"Enter a number from {min} to {max}.");
        }
    }

    static async Task Main()
    {
        Console.WriteLine("RPG Character System");
        try
        {
            while (true)
            {
                int access = Choose("1 Log in | 2 Register | 0 Exit", 0, 2);
                if (access == 0) return;
                try
                {
                    Console.WriteLine("Username:");
                    string user = ReadText();
                    Console.WriteLine("Password:");
                    string folder = Profile.Open(user, ReadPassword(), access == 2);
                    using var session = new FileStream(Path.Combine(folder, "session.lock"),
                        FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                    SaveFile.Folder = folder;
                    Console.WriteLine($"Welcome, {user}.");
                    await ProfileMenu();
                }
                catch (JsonException) { Console.WriteLine("The JSON save is damaged."); }
                catch (FormatException ex) { Console.WriteLine(ex.Message); }
                catch (UnauthorizedAccessException) { Console.WriteLine("Access to the save was denied."); }
                catch (IOException ex) when (!(ex is EndOfStreamException)) { Console.WriteLine(ex.Message); }
            }
        }
        catch (EndOfStreamException) { Console.WriteLine("Input closed."); }
    }

    static string ReadPassword()
    {
        if (Console.IsInputRedirected) return Console.ReadLine() ?? throw new EndOfStreamException();
        var password = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return password.ToString(); }
            if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
            else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
        }
    }

    static async Task ProfileMenu()
    {
        while (true)
        {
            int option = Choose("1 New character | 2 Load | 3 Delete save | 4 Import earlier save | 0 Log out", 0, 4);
            if (option == 0) return;
            if (option == 4)
            {
                if (!File.Exists("character.json") && !File.Exists("character.txt"))
                {
                    Console.WriteLine("No earlier save found in the working folder.");
                    continue;
                }
                var imported = await SaveFile.Read(".");
                Console.WriteLine("Imported into camp. Choose Save to keep it on this profile.");
                await Camp(imported.Hero, imported.Campaign);
            }
            else if (option == 1) await Camp(NewCharacter(), new Campaign());
            else if (!SaveFile.Exists()) Console.WriteLine("No saved character.");
            else if (option == 2)
            {
                var saved = await SaveFile.Read();
                await Camp(saved.Hero, saved.Campaign);
            }
            else if (Choose("Delete the saved character? 1 Yes | 0 Cancel", 0, 1) == 1)
            {
                SaveFile.Delete();
                Console.WriteLine("Save deleted.");
            }
        }
    }

    static Character NewCharacter()
    {
        Console.WriteLine("Character name (1-30 characters):");
        string name = ReadText();
        while (name.Length == 0 || name.Length > 30)
        {
            Console.WriteLine("Enter a name with 1-30 characters.");
            name = ReadText();
        }
        Console.WriteLine("Warrior: steady hits and Shield Bash. Mage: variable damage and Arc Flare. Archer: paired shots and Twin Shot.");
        for (int i = 0; i < Roles.Length; i++)
            Console.WriteLine($"{i + 1} {Roles[i]}");
        return SaveFile.Create(name, Roles[Choose("Choose your class.", 1, Roles.Length) - 1]);
    }

    static async Task Camp(Character hero, Campaign campaign)
    {
        campaign.BattleFinished += campaign.AnnounceProgress;
        Console.WriteLine("Reach the Heartgate and defeat its Warden. Open the battle report to see your objective.");
        while (true)
        {
            Console.WriteLine($"\n{hero.Name} the {hero.Role} | Level {hero.Level} | XP {hero.Experience}/20");
            Console.WriteLine($"HP {hero.Health}/{hero.MaxHealth} | Purse {hero.Gold} | Guild card {hero.CardGold} | Potions {hero.Potions}");
            int option = Choose("1 Fight | 2 Shop | 3 Save | 4 Battle report | 0 Leave camp", 0, 4);
            if (option == 0)
            {
                if (Choose("Leave without saving current changes? 1 Leave | 0 Stay", 0, 1) == 1) return;
            }
            else if (option == 1) SelectFight(hero, campaign);
            else if (option == 2) Shop(hero);
            else if (option == 4) campaign.Report();
            else if (!SaveFile.Exists() || Choose("Replace existing save? 1 Save | 0 Cancel", 0, 1) == 1)
            {
                try
                {
                    await SaveFile.Write(hero, campaign);
                    Console.WriteLine("Character saved.");
                }
                catch (IOException ex) { Console.WriteLine(ex.Message); }
                catch (UnauthorizedAccessException) { Console.WriteLine("Cannot write to this folder."); }
            }
        }
    }

    static void Shop(Character hero)
    {
        while (true)
        {
            Console.WriteLine($"Purse: {hero.Gold} gold | Guild card: {hero.CardGold} gold | Potions: {hero.Potions}/99");
            int option = Choose($"1 Buy potion ({Character.PotionPrice}) | 2 Sell ({Character.SalePrice}) | 3 Deposit | 4 Withdraw | 0 Back", 0, 4);
            if (option == 0) return;
            if (option == 1)
            {
                int pay = Choose("1 Pay with purse | 2 Pay with guild card | 0 Cancel", 0, 2);
                if (pay != 0) Console.WriteLine(hero.BuyPotion(pay == 2) ? "Potion added." : "Check the selected balance and potion limit.");
            }
            else if (option == 2) Console.WriteLine(hero.SellPotion() ? "Sold. Gold added to purse." : "Cannot sell a potion.");
            else
            {
                int amount = Choose("Amount to transfer (0 cancels):", 0, 1000000);
                if (amount > 0) Console.WriteLine(hero.Transfer(amount, option == 3) ? "Transfer complete." : "Check the available balance and receiving limit.");
            }
        }
    }


    static void SelectFight(Character hero, Campaign campaign)
    {
        int count = campaign.OpenAreas;
        for (int i = 0; i < count; i++)
            Console.WriteLine($"{i + 1} {Campaign.Areas[i]} - {Campaign.Enemies[i]}");
        int area = Choose("Choose an expedition, or 0 to return.", 0, count) - 1;
        if (area >= 0) Fight(hero, campaign, area);
    }

    // Guarding builds focus and reduces incoming damage. Spend two focus on a class skill.
    static void Fight(Character hero, Campaign campaign, int area)
    {
        int maxEnemyHealth = 18 + 3 * hero.Level + area * 12;
        int enemyHealth = maxEnemyHealth;
        string enemy = Campaign.Enemies[area];
        int turns = 0;
        int focus = 1;
        // Non-generic FIFO queue keeps just the last three exchange summaries.
        Queue recent = new Queue();
        while (hero.Health > 0 && enemyHealth > 0)
        {
            bool heavy = (turns + 1) % (area == 2 ? 2 : 3) == 0;
            bool ringing = area == 1 && (turns + 1) % 4 == 0;
            Console.WriteLine($"Your HP {hero.Health}/{hero.MaxHealth} | {enemy} HP {enemyHealth} | Focus {focus}/2 | Potions {hero.Potions}");
            if (heavy) Console.WriteLine($"{enemy} is preparing a heavy strike.");
            if (ringing) Console.WriteLine("The Keeper raises its bell to heal. A class skill interrupts it.");
            int action = Choose($"1 Attack | 2 Guard (+1 focus) | 3 {hero.Skill} (2 focus) | 4 Potion | 0 Retreat", 0, 4);
            if (action == 0) break;
            if (action == 3 && focus < 2) { Console.WriteLine("Guard to build focus."); continue; }
            if (action == 4 && !hero.DrinkPotion()) { Console.WriteLine("Need missing HP and a potion."); continue; }

            turns++;
            int dealt = 0;
            if (action == 1) dealt = hero.Attack(Dice);
            if (action == 2) focus = Math.Min(2, focus + 1);
            if (action == 3) { focus = 0; dealt = hero.UseSkill(Dice); }
            if (ringing && action == 3) Console.WriteLine($"{hero.Skill} interrupts the bell.");
            if (action == 4) Console.WriteLine($"Potion used. HP before the enemy strike: {hero.Health}.");
            enemyHealth -= dealt;
            int taken = 0;
            if (enemyHealth > 0)
            {
                if (ringing && action != 3)
                {
                    int restored = Math.Min(6, maxEnemyHealth - enemyHealth);
                    enemyHealth += restored;
                    Console.WriteLine($"The bell restores {restored} enemy HP.");
                }
                taken = Dice.Next(3, 7) + area + hero.Level;
                if (heavy) taken *= 2;
                if (action == 2) taken /= 3;
                hero.TakeDamage(taken);
            }
            string exchange = $"Turn {turns}: dealt {dealt}, took {taken}.";
            Console.WriteLine(exchange);
            recent.Enqueue(exchange);
            if (recent.Count > 3) recent.Dequeue();
        }

        string outcome = "Retreat";
        if (enemyHealth <= 0)
        {
            outcome = "Victory";
            int oldLevel = hero.Level;
            int before = hero.Gold;
            hero.Reward(area);
            Console.WriteLine($"Earned {hero.Gold - before} gold" + (oldLevel < 100 ? " and 10 XP." : "."));
            if (hero.Level > oldLevel) Console.WriteLine($"Level up! You reached level {hero.Level}.");
        }
        else if (hero.Health == 0)
        {
            outcome = "Defeat";
            Console.WriteLine("Final exchanges:");
            foreach (string exchange in recent) Console.WriteLine(exchange);
        }
        campaign.Record(new BattleResult { Area = area, Outcome = outcome, Turns = turns });
        hero.Rest();
        Console.WriteLine("Back at camp, you recover full health.");
    }
}
