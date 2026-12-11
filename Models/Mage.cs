using System;

namespace RPGCharacterSystem.Models;

internal class Mage : Character
{
    public Mage(string name) : base(name) { }
    public override string Role => "Mage";
    public override string Skill => "Arc Flare";
    public override int UseSkill(Random dice) { return 2 * Attack(dice); }
    public override int Attack(Random dice) => Level + WeaponDamage + dice.Next(5, 15);
}
