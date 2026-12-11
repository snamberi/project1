using System;

// A character owns its progression and inventory. Menus request changes through methods.
abstract class Character
{
    public string Name { get; }
    public abstract string Skill { get; }
    public abstract int UseSkill(Random dice);
    public abstract string Role { get; }
    public int Level { get; private set; }
    public int Experience { get; private set; }
    public int Gold { get; private set; }
    public int CardGold { get; private set; }
    public int Potions { get; private set; }
    public int Health { get; private set; }
    public int WeaponDamage { get; private set; }
    public int ArmorDefense { get; private set; }
    public int MaxHealth => (Role == "Warrior" ? 40 : 30) + Level * 5;

    // Equipment upgrades replace the previous item.
    public bool BuyEquipment(bool weapon, int tier)
    {
        if (tier < 1 || tier > 3) return false;
        int price = tier * 10;
        int bonus = tier * 2;
        if (Gold < price || bonus <= (weapon ? WeaponDamage : ArmorDefense)) return false;
        Gold -= price;
        if (weapon) WeaponDamage = bonus;
        else ArmorDefense = bonus;
        return true;
    }
    public const int PotionPrice = 6;
    public const int SalePrice = 3;

    protected Character(string name)
    {
        Name = name;
        Restore(1, 0, 8, 1);
    }

    public void Restore(int level, int experience, int gold, int potions, int cardGold = 0, int weaponDamage = 0, int armorDefense = 0)
    {
        if (level < 1 || level > 100 || experience < 0 || experience >= 20 ||
            cardGold < 0 || cardGold > 1000000 || gold < 0 || gold > 1000000 || potions < 0 || potions > 99)
            throw new FormatException("Character stats are outside their allowed range.");
        if (weaponDamage < 0 || weaponDamage > 6 || weaponDamage % 2 != 0 || armorDefense < 0 || armorDefense > 6 || armorDefense % 2 != 0)
            throw new FormatException("Invalid equipment.");
        WeaponDamage = weaponDamage;
        ArmorDefense = armorDefense;
        Level = level;
        Experience = experience;
        Gold = gold;
        CardGold = cardGold;
        Potions = potions;
        Rest();
    }

    public void Rest() => Health = MaxHealth;
    public void TakeDamage(int damage) => Health = Math.Max(0, Health - Math.Max(0, damage - ArmorDefense));
    public abstract int Attack(Random dice);

    public void Reward(int area)
    {
        Gold = Math.Min(1000000, Gold + 8 + 4 * area);
        if (Level == 100) return;
        Experience += 10;
        if (Experience >= 20)
        {
            Experience -= 20;
            Level++;
        }
    }

    public bool DrinkPotion()
    {
        if (Potions == 0 || Health == MaxHealth) return false;
        Potions--;
        Health = Math.Min(MaxHealth, Health + 15);
        return true;
    }

    public bool Transfer(int amount, bool deposit)
    {
        int source = deposit ? Gold : CardGold;
        int destination = deposit ? CardGold : Gold;
        if (amount <= 0 || amount > source || amount > 1000000 - destination) return false;
        int change = deposit ? amount : -amount;
        CardGold += change;
        Gold -= change;
        return true;
    }

    public bool BuyPotion(bool useCard)
    {
        if ((useCard ? CardGold : Gold) < PotionPrice || Potions == 99) return false;
        if (useCard) CardGold -= PotionPrice;
        else Gold -= PotionPrice;
        Potions++;
        return true;
    }

    public bool SellPotion()
    {
        if (Potions == 0 || Gold > 1000000 - SalePrice) return false;
        Gold += SalePrice;
        Potions--;
        return true;
    }
}

// Each class implements the same attack method with its own damage pattern.
class Warrior : Character
{
    public Warrior(string name) : base(name) { }
    public override string Role => "Warrior";
    public override string Skill => "Shield Bash";
    public override int UseSkill(Random dice) { return Attack(dice) + 6; }
    public override int Attack(Random dice) => Level + WeaponDamage + dice.Next(6, 10);
}

class Mage : Character
{
    public Mage(string name) : base(name) { }
    public override string Role => "Mage";
    public override string Skill => "Arc Flare";
    public override int UseSkill(Random dice) { return 2 * Attack(dice); }
    public override int Attack(Random dice) => Level + WeaponDamage + dice.Next(5, 15);
}

class Archer : Character
{
    public Archer(string name) : base(name) { }
    public override string Role => "Archer";
    public override string Skill => "Twin Shot";
    public override int UseSkill(Random dice) { return Attack(dice) + Attack(dice) / 2; }
    public override int Attack(Random dice) => Level + WeaponDamage + dice.Next(3, 6) + dice.Next(3, 6);
}
