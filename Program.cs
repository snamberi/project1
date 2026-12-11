using RPGCharacterSystem.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using static ConsoleView;
using static InputHelper;

// Coordinates character creation, camp menus, shop and combat.
class Program
{
    static readonly string[] Roles = { "Warrior", "Mage", "Archer" };
    static readonly string[] RoleDetails =
    {
        "Steady hits and Shield Bash", "Volatile magic and Arc Flare", "Paired arrows and Twin Shot"
    };
    // Main menu: one local character, no accounts or passwords.
    static async Task Main(string[] args)
    {
        Initialize(args);
        string notice = "";
        while (true)
        {
            Screen("RPG CHARACTER SYSTEM", "The road to the Heartgate");
            Art(Illustrations.Gate, Gold);
            if (notice.Length > 0) Line(notice, Gold);
            Menu(1, "Create character");
            Menu(2, "Load character");
            Menu(3, "Delete character");
            Menu(0, "Exit");
            try
            {
                int option = Choose(0, 3);
                if (option == 0) return;
                notice = "";
                if (option == 1)
                {
                    if (SaveFile.Exists() && !Confirm("Replace existing character?", "Create")) continue;
                    Character hero = NewCharacter();
                    Campaign campaign = new Campaign();
                    await SaveFile.Write(hero, campaign);
                    await Camp(hero, campaign);
                }
                else if (!SaveFile.Exists()) notice = "No character saved.";
                else if (option == 2)
                {
                    var saved = await SaveFile.Read();
                    await Camp(saved.Hero, saved.Campaign);
                }
                else if (Confirm("Delete character?", "Delete"))
                {
                    SaveFile.Delete();
                    notice = "Character deleted.";
                }
            }
            catch (EndOfStreamException) { return; }
            catch (IOException ex) { notice = ex.Message; }
            catch (UnauthorizedAccessException) { notice = "Cannot access save file."; }
            catch (JsonException) { notice = "Invalid JSON save."; }
            catch (FormatException ex) { notice = ex.Message; }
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
                if (option == 1) Combat.Open(hero, campaign);
                else ShopMenu.Open(hero);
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

}
