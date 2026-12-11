using System;
using System.Globalization;
using System.Linq;
using System.Text;

// Centralizes terminal rendering, colors, layout and plain-text accessibility.
static class ConsoleView
{
    public const ConsoleColor Gold = ConsoleColor.Yellow;
    public const ConsoleColor Ember = ConsoleColor.Red;
    public const ConsoleColor Steel = ConsoleColor.Cyan;
    public const ConsoleColor Moss = ConsoleColor.Green;
    public const ConsoleColor Moon = ConsoleColor.Magenta;
    public const ConsoleColor Ink = ConsoleColor.Gray;
    public const ConsoleColor Dim = ConsoleColor.DarkGray;

    public static ConsoleColor ResultColor(string outcome) => outcome switch
    {
        "Victory" => Moss,
        "Defeat" => Ember,
        _ => Gold
    };

    static bool plain;
    static bool interactive;
    static bool useColor;
    static bool started;
    static int Width => interactive ? Math.Max(16, Math.Min(72, Console.WindowWidth - 1)) : 72;
    static string Rule => new string(plain ? '-' : '─', Width);

    // Detect redirected streams and honor plain mode and NO_COLOR.
    public static void Initialize(string[] args)
    {
        plain = args.Contains("--plain", StringComparer.OrdinalIgnoreCase);
        interactive = !Console.IsInputRedirected && !Console.IsOutputRedirected;
        useColor = !plain && !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("NO_COLOR") == null;
        if (!plain) Console.OutputEncoding = Encoding.UTF8;
    }

    public static void Screen(string title, string subtitle = "", ConsoleColor color = Gold)
    {
        if (started)
        {
            if (interactive && !plain) Console.Clear();
            else Console.WriteLine();
        }
        started = true;

        Write(Rule, color);
        Line(title, color);
        if (subtitle.Length > 0) Line(subtitle, Ink);
        Write(Rule, color);
        Console.WriteLine();
    }

    public static void Line(string text, ConsoleColor color = Ink) => Write("  " + text, color);

    public static void Menu(int key, string title, string detail = "", ConsoleColor color = Gold)
    {
        Write($"  [{key}] ", color, false);
        Write(title, ConsoleColor.White, detail.Length == 0);
        if (detail.Length == 0) return;

        string separator = plain ? "  -  " : "  ·  ";
        if (title.Length + detail.Length + 6 + separator.Length <= Width)
            Write(separator + detail, Ink);
        else
        {
            Console.WriteLine();
            Write("      " + detail, Ink);
        }
    }

    public static void Prompt(string text = "Choose") => Write($"  {text} > ", Gold, false);

    public static void Section(string label)
    {
        Console.WriteLine();
        Line(label, Gold);
    }

    // Scale the meter to the available terminal width.
    public static void Meter(string label, int value, int max, ConsoleColor color)
    {
        int cells = Math.Min(max, Math.Clamp(Width - 34, 5, 24));
        int filled = value <= 0 ? 0 : value >= max ? cells :
            Math.Clamp((int)Math.Round(cells * (double)value / max), 1, Math.Max(1, cells - 1));
        Write($"  {label,-7} [", Ink, false);
        Write(new string(plain ? '#' : '█', filled), color, false);
        Write(new string(plain ? '.' : '░', cells - filled) + $"]  {value}/{max}", Ink);
    }

    public static void Art(string[] first, ConsoleColor color)
    {
        if (Width < first.Max(row => row.Length) + 2) return;
        foreach (string row in first) Line(row, color);
        Console.WriteLine();
    }

    // Draw portraits side by side when space permits; otherwise show the enemy alone.
    public static void Duel(string[] hero, ConsoleColor heroColor, string[] enemy, ConsoleColor enemyColor)
    {
        int left = hero.Max(row => row.Length);
        if (Width < left + enemy.Max(row => row.Length) + 10)
        {
            Art(enemy, enemyColor);
            return;
        }

        for (int i = 0; i < Math.Max(hero.Length, enemy.Length); i++)
        {
            string a = i < hero.Length ? hero[i] : "";
            string b = i < enemy.Length ? enemy[i] : "";
            Write("    " + a.PadRight(left), heroColor, false);
            Write("      " + b, enemyColor);
        }
        Console.WriteLine();
    }

    // Remove control and formatting characters before writing user-provided text.
    public static string SafeName(string name) =>
        string.Concat(name.EnumerateRunes()
            .Where(rune => Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Control or UnicodeCategory.Format))
            .Select(rune => rune.ToString()));

    static void Write(string text, ConsoleColor color, bool newline = true)
    {
        text = SafeName(text);
        if (useColor)
        {
            try
            {
                Console.ForegroundColor = color;
                Output(text, newline);
            }
            finally
            {
                Console.ResetColor();
            }
        }
        else Output(text, newline);
    }

    static void Output(string text, bool newline)
    {
        if (newline) Console.WriteLine(text);
        else Console.Write(text);
    }
}
