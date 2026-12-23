// Rule checks plus a bot that plays full runs. Usage: dotnet run --project Tests/Sim
using System;
using System.Collections.Generic;
using System.Linq;
using Lanternreach.Core;

static class Program
{
    static int failures;

    static void Check(bool ok, string name)
    {
        if (!ok) failures++;
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + name);
    }

    static int Main()
    {
        Rules();
        var times = new List<double>();
        for (uint seed = 1; seed <= 200; seed++)
        {
            var sim = new Sim(Sim.NewGame(seed * 7919));
            double t = Play(sim, 3 * 3600, seed == 1);
            if (t < 0) Console.WriteLine($"  seed {seed}: no win, lighthouse {sim.LighthouseLevel}, held {sim.HeldCount}, troops {sim.S.troops}, quest {sim.S.questIndex}");
            else times.Add(t / 60);
        }
        times.Sort();
        Check(times.Count == 200, $"bot captures the citadel on every seed ({times.Count}/200)");
        if (times.Count > 0) Console.WriteLine($"  minutes to win: fastest {times[0]:0.0}, median {times[times.Count / 2]:0.0}, slowest {times[^1]:0.0}");
        Console.WriteLine(failures == 0 ? "All checks passed" : failures + " checks failed");
        return failures == 0 ? 0 : 1;
    }

    static void Rules()
    {
        var sim = new Sim(Sim.NewGame(1));
        Check(sim.S.tiles.Count == 61, "map has 61 islands");
        for (int l = 2; l <= Balance.MaxLevel; l++)
            Check(Balance.TimberCost(BuildingKind.Lighthouse, l) <= Balance.Cap(l - 1) && Balance.IronCost(BuildingKind.Lighthouse, l) <= Balance.Cap(l - 1),
                $"lighthouse {l} fits in level {l - 1} storage");

        double before = sim.Get(Res.Timber);
        Check(sim.Build(1, BuildingKind.Fishery) == null, "can build a fishery");
        Check(sim.Get(Res.Timber) == before - 25, "building is paid for");
        Check(sim.Build(2, BuildingKind.Sawmill) != null, "one builder at a time");
        sim.Tick(6);
        Check(sim.LevelOf(BuildingKind.Fishery) == 1, "fishery completes");
        Check(sim.Build(1, BuildingKind.Fishery) != null, "level is capped by the lighthouse");
        Check(sim.ClaimQuest() == null && sim.ClaimQuest() != null, "quest pays once");

        int far = sim.S.tiles.FindIndex(t => t.Distance == 3);
        Check(sim.Send(MissionKind.Scout, far) != null, "cannot scout deep mist");
        int near = sim.S.tiles.FindIndex(t => t.Distance == 1);
        Check(sim.Send(MissionKind.Beacon, near) != null, "cannot claim an unscouted island");
        Check(sim.Send(MissionKind.Scout, near) == null, "can scout a neighbour");
        sim.Tick(10);
        Check(sim.Send(MissionKind.Beacon, near) == null, "can light a beacon");
        sim.Tick(10);
        Check(sim.HeldCount == 2, "beacon claims the island");

        sim.S.res[(int)Res.Oil] = 0;
        foreach (var t in sim.S.tiles.Where(t => t.Distance == 1)) t.state = TileState.Held;
        sim.Tick(25);
        Check(sim.HeldCount < 7, "beacons go dark without oil");

        var idle = new Sim(Sim.NewGame(3));
        idle.Tick(3600);
        Check(idle.S.res.All(r => r >= 0 && r <= idle.Cap && !double.IsNaN(r)), "an ignored city stays within bounds");
        Check(idle.CheckBuild(1, BuildingKind.OilPress) == null, "an ignored city can still recover");

        var away = new Sim(Sim.NewGame(4));
        away.Build(1, BuildingKind.Sawmill);
        var stores = away.S.res.ToArray();
        away.Offline(8 * 3600);
        Check(Enumerable.Range(0, 4).All(i => away.S.res[i] >= stores[i]), "time away never costs resources");
        Check(away.LevelOf(BuildingKind.Sawmill) == 1, "time away finishes construction");
        Check(away.ClaimGift(1_800_000_000) == null && away.ClaimGift(1_800_000_060) != null, "daily gift pays once");
    }

    /// <summary>A reasonable player acting once every two seconds. Returns seconds to victory, or -1.</summary>
    static double Play(Sim sim, double limit, bool log)
    {
        int quest = 0;
        while (sim.S.clock < limit)
        {
            sim.ClaimQuest();
            if (log && sim.S.questIndex != quest) { quest = sim.S.questIndex; Console.WriteLine($"  {sim.S.clock / 60,5:0.0} min  {Quests.All[quest - 1].Text}"); }
            if (sim.S.won) return sim.S.clock;
            BuildSomething(sim);
            if (sim.LevelOf(BuildingKind.Barracks) > 0) sim.Train();
            Explore(sim);
            if (sim.S.buildPlot >= 0 && sim.S.glints > 0) sim.FinishBuild();
            sim.Tick(2);
        }
        return -1;
    }

    static readonly BuildingKind[] Order = { BuildingKind.Fishery, BuildingKind.Sawmill, BuildingKind.OilPress, BuildingKind.Houses, BuildingKind.Mine, BuildingKind.Barracks, BuildingKind.Houses, BuildingKind.OilPress };

    static void BuildSomething(Sim sim)
    {
        for (int i = 0; i < Order.Length; i++)
            if (sim.S.plots[i + 1].level == 0) { sim.Build(i + 1, Order[i]); return; }
        int low = Enumerable.Range(1, Order.Length).OrderBy(i => sim.S.plots[i].level).First();
        if (sim.S.plots[low].level < sim.LighthouseLevel) sim.Build(low, sim.S.plots[low].kind);
        else sim.Build(0, BuildingKind.Lighthouse);
    }

    static void Explore(Sim sim)
    {
        if (sim.S.mission != MissionKind.None) return;
        var tiles = sim.S.tiles;
        for (int i = 0; i < tiles.Count; i++)
            if (tiles[i].guard > 0 && sim.Power >= tiles[i].guard * 1.2 && sim.Send(MissionKind.Attack, i) == null) return;
        var goal = tiles.First(t => t.kind == TileKind.RivalCitadel);
        var order = Enumerable.Range(0, tiles.Count).OrderBy(i => Hex(tiles[i], goal) + tiles[i].Distance * 0.5).ToList();
        if (sim.Rate(Res.Oil) > 0.1 && !sim.Storming)
            foreach (int i in order) if (sim.Send(MissionKind.Beacon, i) == null) return;
        if (sim.Get(Res.Food) > 60)
            foreach (int i in order) if (sim.Send(MissionKind.Scout, i) == null) return;
    }

    static int Hex(Tile a, Tile b) => (Math.Abs(a.q - b.q) + Math.Abs(a.r - b.r) + Math.Abs(a.q + a.r - b.q - b.r)) / 2;
}
