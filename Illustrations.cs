using System;

// Stores fixed-width ASCII artwork and maps classes and areas to their visual themes.
static class Illustrations
{
    public static readonly string[] Gate = Rows("""
                                      .       *
                         .                           .
               /\               /^\         /\
          /\  /  \      /\     /   \   /\  /  \    /\
         /  \/    \____/  \___|  +  |_/  \/    \__/  \
    ~~~~'              |||||||[  ^  ]|||||||           '~~~~
                        |  _  | /_\ |  _  |
                        | |_| | | | | |_| |
                     ___|_____|_|_|_|_____|___
              _ __-''             .             ''-__ _
    """);

    public static readonly string[] Fire = Rows("""
            .     )
                ) /       .
          .    / (    )
              (   )  /
             / ) (  (
            ( (_/ )  )
             \______/
           ___\/__\/___
    """);

    public static readonly string[] Potion = Rows("""
             ___
            [===]
             | |
           .'   '.
          /       \
         | ~~~~~~~ |
         |  .  o   |
          \_______/
    """);

    static readonly string[] Warrior = Rows("""
          .------.
          | _  _ |
          |  __  |       /\
        .-'------'-.    / /
       /|   ____   |\  / /
      / |  / ++ \  | \/_/
         \ \____/ /    +
          /_/  \_\
    """);

    static readonly string[] Mage = Rows("""
             /\
            /__\        . *
         __/____\__   * ( ) .
           |o  o|        |
         .-'----'-.      |
        / /  <>  \ \____/|
          |      |       |
         /________\
    """);

    static readonly string[] Archer = Rows("""
             ___
           .'   '.      )
          /  o o  \    /|
          \_ \_/ _/   / |
        .---'---'---./--+--->
        \  ___     / \  |
         \___/ \__/   \ |
          /_/ \_\       )
    """);

    static readonly string[] Husk = Rows("""
            ____
          .'    '.
      _   | x  x |    _
     / \__|  __  |___/ \
     \___ '------' ____/
         \_  __  _/
          / /  \ \
         (_/    \_)
    """);

    static readonly string[] Keeper = Rows("""
             /\
           .'  '.      ~
          / o  o \     /\
         /________\   /  \
          /| /\ |\    [__]
         / |/  \| \____()
           /    \
          /______\
    """);

    static readonly string[] Warden = Rows("""
        \   /\ /\   /
         \_/  V  \_/
           | ^ ^ |
      _  .-'--^--'-.  _
     | |/|   [X]   |\| |
     |X| |  _____  | |X|
     |_|  ./     \.  |_|
         /__\   /__\
    """);

    // Select the portrait corresponding to the current character class.
    public static string[] Hero(string role) => role switch
    {
        "Warrior" => Warrior,
        "Mage" => Mage,
        _ => Archer
    };

    public static ConsoleColor HeroColor(string role) => role switch
    {
        "Warrior" => ConsoleView.Steel,
        "Mage" => ConsoleView.Moon,
        _ => ConsoleView.Moss
    };

    public static string[] Enemy(int area) => area switch
    {
        0 => Husk,
        1 => Keeper,
        _ => Warden
    };

    public static ConsoleColor AreaColor(int area) => area switch
    {
        0 => ConsoleView.Ember,
        1 => ConsoleView.Steel,
        _ => ConsoleView.Moon
    };

    // Normalize line endings and split artwork into independently rendered rows.
    static string[] Rows(string art) =>
        art.Replace("\r", "").Split('\n');
}
