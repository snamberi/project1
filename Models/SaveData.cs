using System.Collections.Generic;

namespace RPGCharacterSystem.Models;

internal class SaveData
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
