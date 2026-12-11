using System;

namespace RPGCharacterSystem.Models;

internal class Archer : Character
{
    public Archer(string name) : base(name) { }
    public override string Role => "Archer";
    public override string Skill => "Twin Shot";
    public override int UseSkill(Random dice) { return Attack(dice) + Attack(dice) / 2; }
    public override int Attack(Random dice) => Level + WeaponDamage + dice.Next(3, 6) + dice.Next(3, 6);
}
