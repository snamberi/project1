using System;
using System.Collections.Generic;
using System.Linq;

// A result is also the payload for the event fired after an expedition ends.
class BattleResult
{
    public int Area { get; set; }
    public string Outcome { get; set; }
    public int Turns { get; set; }
}

delegate void BattleHandler(BattleResult result);

class Campaign
{
    public static readonly string[] Areas = { "Ash Trail", "Sunken Watch", "The Heartgate" };
    public static readonly string[] Enemies = { "Husk", "Bell Keeper", "Gate Warden" };
    public static readonly string[] Outcomes = { "Victory", "Retreat", "Defeat" };
    readonly List<BattleResult> history = new List<BattleResult>();
    public IReadOnlyList<BattleResult> History => history.AsReadOnly();
    public event BattleHandler BattleFinished;

    int Wins(int area) => history.Count(b => b.Area == area && b.Outcome == "Victory");
    public int OpenAreas => Wins(1) >= 2 ? 3 : Wins(0) >= 2 ? 2 : 1;
    public bool Available(int area) => area >= 0 && area < OpenAreas;

    public void Record(BattleResult result)
    {
        history.Add(result);
        BattleFinished?.Invoke(result);
    }

    public void AnnounceProgress(BattleResult result)
    {
        Console.WriteLine($"{result.Outcome} at {Areas[result.Area]} after {result.Turns} turns.");
        if (result.Outcome != "Victory") return;
        int wins = Wins(result.Area);
        if (result.Area < Areas.Length - 1 && wins == 2)
            Console.WriteLine($"New expedition unlocked: {Areas[result.Area + 1]}.");
        if (result.Area == Areas.Length - 1 && wins == 1)
            Console.WriteLine("The Gate Warden falls. The Heartgate is open. Campaign complete!");
    }

    // Group all attempts by area, then rank successful runs by turns taken.
    public void Report()
    {
        int last = OpenAreas - 1;
        if (last < Areas.Length - 1)
            Console.WriteLine($"Objective: win twice at {Areas[last]} ({Wins(last)}/2).");
        else Console.WriteLine(Wins(last) == 0 ? "Objective: defeat the Gate Warden." : "Campaign complete.");
        if (history.Count == 0) { Console.WriteLine("No expeditions recorded yet."); return; }
        var latest = history.Last();
        Console.WriteLine($"Latest expedition: {Areas[latest.Area]}, {latest.Outcome}, {latest.Turns} turns.");
        foreach (var group in history.GroupBy(b => b.Area).OrderBy(g => g.Key))
        {
            var victories = group.Where(b => b.Outcome == "Victory").OrderBy(b => b.Turns).ToList();
            double rate = 100.0 * victories.Count / group.Count();
            string best = victories.Count == 0 ? "-" : victories[0].Turns.ToString();
            Console.WriteLine($"{Areas[group.Key]} | {group.Count()} attempts | {rate:F0}% wins | Best turns: {best}");
        }
    }
}
