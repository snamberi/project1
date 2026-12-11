using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using static ConsoleView;

// Reusable input and confirmation methods.
static class InputHelper
{
    public static string ReadText() => (Console.ReadLine() ?? throw new EndOfStreamException()).Trim();

    // Repeat the prompt until the player enters a valid menu number.
    public static int Choose(int min, int max, string label = "Choose")
    {
        while (true)
        {
            Prompt(label);
            if (int.TryParse(ReadText(), out int choice) && choice >= min && choice <= max)
                return choice;
            Line($"Enter a number from {min} to {max}.", Ember);
        }
    }

    public static bool Confirm(string question, string accept, string cancel = "Cancel")
    {
        Section(question);
        Menu(1, accept);
        Menu(0, cancel);
        return Choose(0, 1) == 1;
    }

    public static void ReturnToCamp()
    {
        Console.WriteLine();
        Menu(0, "Return to camp");
        Choose(0, 0);
    }

}
