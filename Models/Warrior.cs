using System;

namespace RPGCharacterSystem.Models;

internal class Warrior : Character
{
    public Warrior(string name) : base(name) { }
    public override string Role => "Warrior";
    public override string Skill => "Shield Bash";
    public override int UseSkill(Random dice) { return Attack(dice) + 6; }
    public override int Attack(Random dice) => Level + WeaponDamage + dice.Next(6, 10);
}
