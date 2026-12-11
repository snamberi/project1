using RPGCharacterSystem.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using System;
using System.IO;

// One local JSON save file stores character stats and battle history.
static class SaveFile
{
    const string JsonPath = "character.json";
    public static bool Exists() => File.Exists(JsonPath);
    public static void Delete() => File.Delete(JsonPath);

    public static async Task Write(Character hero, Campaign campaign)
    {
        SaveData data = new SaveData {
            Version = 2, CardGold = hero.CardGold, Name = hero.Name, Role = hero.Role, Level = hero.Level,
            Experience = hero.Experience, Gold = hero.Gold, Potions = hero.Potions,
            WeaponDamage = hero.WeaponDamage, ArmorDefense = hero.ArmorDefense,
            Battles = campaign.History.ToList()
        };
        using FileStream output = File.Create(JsonPath);
        await JsonSerializer.SerializeAsync(output, data, new JsonSerializerOptions { WriteIndented = true });
    }

    public static async Task<(Character Hero, Campaign Campaign)> Read()
    {
        using FileStream stream = File.OpenRead(JsonPath);
        SaveData data = await JsonSerializer.DeserializeAsync<SaveData>(stream);
        if (data == null || (data.Version != 1 && data.Version != 2) || string.IsNullOrWhiteSpace(data.Name) ||
            data.Name.Length > 30 || data.Battles == null)
            throw new FormatException("Incomplete or unsupported save.");
        Character hero = Create(data.Name, data.Role);
        hero.Restore(data.Level, data.Experience, data.Gold, data.Potions, data.CardGold, data.WeaponDamage, data.ArmorDefense);
        Campaign campaign = new Campaign();
        foreach (BattleResult battle in data.Battles)
        {
            if (battle == null || !campaign.Available(battle.Area) || battle.Turns < 0 || (battle.Outcome != "Retreat" && battle.Turns == 0) ||
                !Campaign.Outcomes.Contains(battle.Outcome))
                throw new FormatException("Invalid battle history.");
            campaign.Record(battle);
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
