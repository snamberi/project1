using RPGCharacterSystem.Models;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using static ConsoleView;
using static InputHelper;

static class ShopMenu
{
    // Route purchases, sales and transfers through validated character methods.
    public static void Open(Character hero)
    {
        string notice = "";
        while (true)
        {
            Screen("GUILD SHOP", "Potions & guild card", Moss);
            Art(Illustrations.Potion, Moss);
            Line($"Purse {hero.Gold}g  |  Guild card {hero.CardGold}g  |  Potions {hero.Potions}/99");
            if (notice.Length > 0) Line(notice, Gold);
            Section("TRANSACTIONS");
            Menu(1, "Buy potion", $"{Character.PotionPrice}g");
            Menu(2, "Sell potion", $"{Character.SalePrice}g");
            Menu(3, "Deposit", "Purse to guild card");
            Menu(4, "Withdraw", "Guild card to purse");
            Menu(5, "Buy weapon");
            Menu(6, "Buy armor");
            Menu(0, "Back to camp");
            int option = Choose(0, 6);
            if (option == 0) return;
            notice = "";

            if (option == 1)
            {
                Section("PAYMENT");
                Menu(1, "Pay with purse", $"{hero.Gold}g available");
                Menu(2, "Pay with guild card", $"{hero.CardGold}g available");
                Menu(0, "Cancel");
                int pay = Choose(0, 2);
                if (pay != 0)
                    notice = hero.BuyPotion(pay == 2) ? "Potion added." : "Check the selected balance and potion limit.";
            }
            else if (option == 2)
            {
                notice = hero.SellPotion() ? "Sold. Gold added to purse." : "Cannot sell a potion.";
            }
            else if (option == 5 || option == 6)
            {
                string item = option == 5 ? "Weapon" : "Armor";
                Menu(1, "Basic " + item, "10g / +2");
                Menu(2, "Iron " + item, "20g / +4");
                Menu(3, "Steel " + item, "30g / +6");
                Menu(0, "Cancel");
                int tier = Choose(0, 3);
                if (tier > 0) notice = hero.BuyEquipment(option == 5, tier) ? "Equipment upgraded." : "Not enough gold or already equipped better gear.";
            }
            else
            {
                int available = option == 3 ? hero.Gold : hero.CardGold;
                Section($"{available}g available. Enter 0 to cancel.");
                int amount = Choose(0, 1000000, "Amount in gold");
                if (amount > 0)
                    notice = hero.Transfer(amount, option == 3) ? "Transfer complete." : "Check the available balance and receiving limit.";
            }
        }
    }

}
