using RPGCharacterSystem.Models;
using System;
using System.IO;
using System.Collections.Generic;

// Save character stats on separate lines, followed by battle history.
static class SaveFile
{
    const string Path = "character.txt";
    public static bool Exists() => File.Exists(Path);
    public static void Delete() => File.Delete(Path);

    public static void Write(Character hero, Campaign campaign)
    {
        List<string> lines = new List<string>();
        lines.Add(hero.Name);
        lines.Add(hero.Role);
        lines.Add(hero.Level.ToString());
        lines.Add(hero.Experience.ToString());
        lines.Add(hero.Gold.ToString());
        lines.Add(hero.CardGold.ToString());
        lines.Add(hero.Potions.ToString());
        lines.Add(hero.WeaponDamage.ToString());
        lines.Add(hero.ArmorDefense.ToString());
        foreach (BattleResult battle in campaign.History)
            lines.Add($"{battle.Area}|{battle.Outcome}|{battle.Turns}");
        File.WriteAllLines(Path, lines);
    }

    public static (Character Hero, Campaign Campaign) Read()
    {
        string[] lines = File.ReadAllLines(Path);
        if (lines.Length < 9 || string.IsNullOrWhiteSpace(lines[0]) || lines[0].Length > 30)
            throw new FormatException("Invalid save file.");
        Character hero = Create(lines[0], lines[1]);
        hero.Restore(int.Parse(lines[2]), int.Parse(lines[3]), int.Parse(lines[4]),
            int.Parse(lines[6]), int.Parse(lines[5]), int.Parse(lines[7]), int.Parse(lines[8]));
        Campaign campaign = new Campaign();
        for (int i = 9; i < lines.Length; i++)
        {
            string[] parts = lines[i].Split('|');
            if (parts.Length != 3) throw new FormatException("Invalid battle history.");
            int area = int.Parse(parts[0]);
            int turns = int.Parse(parts[2]);
            string outcome = parts[1];
            if (!campaign.Available(area) || turns < 0 ||
                (outcome != "Retreat" && turns == 0) ||
                Array.IndexOf(Campaign.Outcomes, outcome) < 0)
                throw new FormatException("Invalid battle history.");
            campaign.Record(new BattleResult { Area = area, Outcome = outcome, Turns = turns });
        }
        return (hero, campaign);
    }

    public static Character Create(string name, string role)
    {
        switch (role)
        {
            case "Warrior": return new Warrior(name);
            case "Mage": return new Mage(name);
            case "Archer": return new Archer(name);
            default: throw new FormatException("Unknown character class.");
        }
    }
}
