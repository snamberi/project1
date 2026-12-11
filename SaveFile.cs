using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using System;
using System.Globalization;
using System.IO;

// One plain-text save slot. Finish writing the temporary file before replacing the old save.
static class SaveFile
{
    public static string Folder { get; set; }

    static string JsonPath => Path.Combine(Folder, "character.json");
    public static bool BackupExists() => File.Exists(JsonPath + ".bak");
    public static bool Exists() => File.Exists(JsonPath);
    public static void Delete()
    {
        File.Delete(JsonPath);
        File.Delete(JsonPath + ".bak");
    }

    public static async Task Write(Character hero, Campaign campaign)
    {
        var data = new SaveData {
            Version = 2, CardGold = hero.CardGold, Name = hero.Name, Role = hero.Role, Level = hero.Level,
            Experience = hero.Experience, Gold = hero.Gold, Potions = hero.Potions,
            WeaponDamage = hero.WeaponDamage, ArmorDefense = hero.ArmorDefense,
            Battles = campaign.History.ToList()
        };
        string temp = JsonPath + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using (var stream = File.Create(temp))
                await JsonSerializer.SerializeAsync(stream, data, new JsonSerializerOptions { WriteIndented = true });
            // Preserve the previous complete save before replacing it.
            if (File.Exists(JsonPath)) File.Replace(temp, JsonPath, JsonPath + ".bak");
            else File.Move(temp, JsonPath);
        }
        finally { File.Delete(temp); }
    }

    public static async Task<(Character Hero, Campaign Campaign)> Read(string folder = null, bool backup = false)
    {
        string directory = folder ?? Folder;
        string json = Path.Combine(directory, backup ? "character.json.bak" : "character.json");
        if (backup && !File.Exists(json)) throw new IOException("No backup available.");
        if (!File.Exists(json)) return (LoadLegacy(Path.Combine(directory, "character.txt")), new Campaign());
        using var stream = File.OpenRead(json);
        var data = await JsonSerializer.DeserializeAsync<SaveData>(stream);
        if (data == null || (data.Version != 1 && data.Version != 2) || string.IsNullOrWhiteSpace(data.Name) ||
            data.Name.Length > 30 || data.Battles == null)
            throw new FormatException("Incomplete or unsupported save.");
        Character hero = Create(data.Name, data.Role);
        hero.Restore(data.Level, data.Experience, data.Gold, data.Potions, data.CardGold, data.WeaponDamage, data.ArmorDefense);
        var campaign = new Campaign();
        foreach (var battle in data.Battles)
        {
            if (battle == null || !campaign.Available(battle.Area) || battle.Turns < 0 || (battle.Outcome != "Retreat" && battle.Turns == 0) ||
                !Campaign.Outcomes.Contains(battle.Outcome))
                throw new FormatException("Invalid battle history.");
            campaign.Record(battle);
        }
        return (hero, campaign);
    }

    static int ReadNumber(string text)
    {
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
            throw new FormatException("Invalid number in save.");
        return value;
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

    static Character LoadLegacy(string path)
    {
        string[] lines = File.ReadAllLines(path);
        if (lines.Length != 7 || lines[0] != "RPG1" || string.IsNullOrWhiteSpace(lines[1]) || lines[1].Length > 30)
            throw new FormatException("Invalid character file.");
        Character hero = Create(lines[1], lines[2]);
        hero.Restore(ReadNumber(lines[3]), ReadNumber(lines[4]), ReadNumber(lines[5]), ReadNumber(lines[6]));
        return hero;
    }
}

// Only simple data crosses the file boundary. Class behavior is rebuilt when loading.
class SaveData
{
    public int Version { get; set; }
    public string Name { get; set; }
    public string Role { get; set; }
    public int Level { get; set; }
    public int Experience { get; set; }
    public int Gold { get; set; }
    public int CardGold { get; set; }
    public int Potions { get; set; }
    public int WeaponDamage { get; set; }
    public int ArmorDefense { get; set; }
    public List<BattleResult> Battles { get; set; }
}
