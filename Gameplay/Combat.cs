using RPGCharacterSystem.Models;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using static ConsoleView;
using static InputHelper;

static class Combat
{
    static readonly Random Dice = new Random();
    static readonly string[] AreaDetails =
    {
        "Heavy strike every third turn", "Interrupt the healing bell with a skill",
        "Heavy strike every other turn"
    };

    // Display unlocked expeditions and subscribe to battle progress for this fight.
    public static void Open(Character hero, Campaign campaign)
    {
        Screen("EXPEDITION MAP", campaign.Objective, Steel);
        Art(Illustrations.Gate, Dim);
        for (int i = 0; i < Campaign.Areas.Length; i++)
        {
            ConsoleColor color = Illustrations.AreaColor(i);
            if (campaign.Available(i))
                Menu(i + 1, Campaign.Areas[i], $"{Campaign.Enemies[i]} / {AreaDetails[i]}", color);
            else
                Line($"[Locked] {Campaign.Areas[i]}  -  Win twice at {Campaign.Areas[i - 1]}.", Dim);
        }
        Menu(0, "Back to camp");
        int area = Choose(0, campaign.OpenAreas) - 1;
        if (area < 0) return;

        campaign.BattleFinished += campaign.AnnounceProgress;
        try { Fight(hero, campaign, area); }
        finally { campaign.BattleFinished -= campaign.AnnounceProgress; }
    }

    // Guarding builds focus and reduces incoming damage. A class skill costs two focus.
    static void Fight(Character hero, Campaign campaign, int area)
    {
        // Scale enemy health with level while keeping fights within a similar turn range.
        int maxEnemyHealth = 18 + 3 * hero.Level + area * 12;
        int enemyHealth = maxEnemyHealth;
        string enemy = Campaign.Enemies[area];
        int turns = 0;
        int focus = 1;
        Queue recent = new Queue();
        List<string> feedback = new List<string>();
        string notice = "";

        while (hero.Health > 0 && enemyHealth > 0)
        {
            bool heavy = (turns + 1) % (area == 2 ? 2 : 3) == 0;
            bool ringing = area == 1 && (turns + 1) % 4 == 0;
            ConsoleColor enemyColor = Illustrations.AreaColor(area);
            ConsoleColor heroColor = Illustrations.HeroColor(hero.Role);
            Screen(Campaign.Areas[area].ToUpperInvariant(), $"{SafeName(hero.Name)} vs. {enemy}  /  Turn {turns + 1}", enemyColor);
            Duel(Illustrations.Hero(hero.Role), heroColor, Illustrations.Enemy(area), enemyColor);
            Meter("Hero HP", hero.Health, hero.MaxHealth, Moss);
            Meter("Foe HP", enemyHealth, maxEnemyHealth, Ember);
            Meter("Focus", focus, 2, Steel);
            Line($"Potions  {hero.Potions}");

            if (feedback.Count > 0)
            {
                Section("LAST EXCHANGE");
                foreach (string message in feedback) Line(message);
            }
            if (heavy) Line($"Incoming heavy strike from the {enemy}.", Ember);
            if (ringing) Line("Healing bell incoming. Interrupt it with a class skill.", Gold);
            if (notice.Length > 0) Line(notice, Gold);

            Section("YOUR MOVE");
            Menu(1, "Attack");
            Menu(2, "Guard", "+1 focus and reduced damage", Steel);
            Menu(3, hero.Skill, focus == 2 ? "Ready" : "Requires 2 focus", focus == 2 ? heroColor : Dim);
            Menu(4, "Drink potion", "+15 HP", Moss);
            Menu(0, "Retreat");
            int action = Choose(0, 4);
            if (action == 0) break;
            if (action == 3 && focus < 2)
            {
                notice = "Guard to build focus.";
                continue;
            }
            if (action == 4 && !hero.DrinkPotion())
            {
                notice = "Need missing HP and a potion.";
                continue;
            }

            notice = "";
            feedback.Clear();
            turns++;
            int dealt = 0;
            if (action == 1) dealt = hero.Attack(Dice);
            if (action == 2) focus = Math.Min(2, focus + 1);
            if (action == 3)
            {
                focus = 0;
                dealt = hero.UseSkill(Dice);
            }
            if (ringing && action == 3) feedback.Add($"{hero.Skill} interrupts the bell.");
            if (action == 4) feedback.Add($"Potion used. HP before the enemy strike: {hero.Health}.");
            enemyHealth -= dealt;

            int taken = 0;
            if (enemyHealth > 0)
            {
                if (ringing && action != 3)
                {
                    int restored = Math.Min(6, maxEnemyHealth - enemyHealth);
                    enemyHealth += restored;
                    feedback.Add($"The bell restores {restored} enemy HP.");
                }
                // Incoming damage grows more slowly than maximum hero health.
                taken = Dice.Next(3, 7) + area + (hero.Level + 1) / 2;
                if (heavy) taken *= 2;
                if (action == 2) taken /= 3;
                int beforeHit = hero.Health;
                hero.TakeDamage(taken);
                taken = beforeHit - hero.Health;
            }
            string exchange = $"Turn {turns}  |  {dealt} damage dealt  /  {taken} damage taken";
            feedback.Add(exchange);
            recent.Enqueue(exchange);
            if (recent.Count > 3) recent.Dequeue();
        }

        string outcome = enemyHealth <= 0 ? "Victory" : hero.Health == 0 ? "Defeat" : "Retreat";
        ConsoleColor outcomeColor = ResultColor(outcome);
        Screen(outcome.ToUpperInvariant(), Campaign.Areas[area], outcomeColor);
        if (outcome == "Victory")
        {
            int oldLevel = hero.Level;
            int before = hero.Gold;
            hero.Reward(area);
            foreach (string message in feedback) Line(message);
            Line($"Earned {hero.Gold - before} gold" + (oldLevel < 100 ? " and 10 XP." : "."), Gold);
            if (hero.Level > oldLevel) Line($"Level up! You reached level {hero.Level}.", Moss);
        }
        else if (outcome == "Defeat")
        {
            Section("FINAL EXCHANGES");
            foreach (string exchange in recent) Line(exchange);
        }

        campaign.Record(new BattleResult { Area = area, Outcome = outcome, Turns = turns });
        hero.Rest();
        Line("Back at camp, you recover full health.", Dim);
        ReturnToCamp();
    }
}
