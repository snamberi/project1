using System;
using System.Collections.Generic;
using System.Linq;
using static ConsoleView;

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
    public string Objective
    {
        get
        {
            int current = OpenAreas - 1;
            if (current < Areas.Length - 1)
                return $"Objective: win twice at {Areas[current]} ({Wins(current)}/2).";
            return Wins(current) == 0 ? "Objective: defeat the Gate Warden." : "Campaign complete.";
        }
    }

    public void Record(BattleResult result)
    {
        history.Add(result);
        BattleFinished?.Invoke(result);
    }

    public void AnnounceProgress(BattleResult result)
    {
        Line($"{result.Outcome} at {Areas[result.Area]} after {result.Turns} turns.", ResultColor(result.Outcome));
        if (result.Outcome != "Victory") return;
        int wins = Wins(result.Area);
        if (result.Area < Areas.Length - 1 && wins == 2)
            Line($"New expedition unlocked: {Areas[result.Area + 1]}.", Gold);
        if (result.Area == Areas.Length - 1 && wins == 1)
            Line("The Gate Warden falls. The Heartgate is open. Campaign complete!", Gold);
    }

    // Group all attempts by area, then rank successful runs by turns taken.
    public void Report()
    {
        Line(Objective, Gold);
        if (history.Count == 0)
        {
            Line("No expeditions recorded yet.", Dim);
            return;
        }

        var latest = history.Last();
        Section("LATEST EXPEDITION");
        Line($"{Areas[latest.Area]}  /  {latest.Outcome}  /  {latest.Turns} turns", ResultColor(latest.Outcome));
        Section("RESULTS BY AREA");
        foreach (var group in history.GroupBy(b => b.Area).OrderBy(g => g.Key))
        {
            var victories = group.Where(b => b.Outcome == "Victory").OrderBy(b => b.Turns).ToList();
            int attempts = group.Count();
            Line(Areas[group.Key], Illustrations.AreaColor(group.Key));
            Meter("Wins", victories.Count, attempts, Moss);
            string best = victories.Count == 0 ? "No victories yet" : $"Fastest win: {victories[0].Turns} turns";
            Line($"{100.0 * victories.Count / attempts:F0}% win rate  |  {best}", Dim);
            Console.WriteLine();
        }
    }
}
