using System;
using System.Collections.Generic;
using System.Linq;

namespace Lanternreach.Core
{
    /// <summary>
    /// The complete game rules, with no Unity dependency. Commands return null on success or a
    /// player-facing reason for refusal. Call <see cref="Tick"/> with elapsed seconds.
    /// </summary>
    public sealed class Sim
    {
        public GameState S { get; }
        public event Action<string> Message = delegate { };

        public Sim(GameState state) { S = state; }

        // ---------- New game ----------

        public static GameState NewGame(uint seed)
        {
            var s = new GameState { rng = seed == 0 ? 1 : seed, stormIn = Balance.StormEvery, rivalTimer = Balance.RivalEvery };
            s.res[(int)Res.Food] = 120;
            s.res[(int)Res.Timber] = 140;
            s.res[(int)Res.Oil] = 90;
            for (int i = 0; i < Balance.PlotCount; i++) s.plots.Add(new Plot());
            s.plots[0].kind = BuildingKind.Lighthouse;
            s.plots[0].level = 1;

            // Ring 1 always offers one of each resource, so no seed starts starved.
            var first = new List<TileKind> { TileKind.Forest, TileKind.FishingGround, TileKind.OilGrove, TileKind.IronRocks, TileKind.Ruins, TileKind.Barren };
            var random = new[] { TileKind.Forest, TileKind.FishingGround, TileKind.OilGrove, TileKind.IronRocks, TileKind.Barren, TileKind.Ruins };
            int n = Balance.MapRadius;
            for (int q = -n; q <= n; q++)
            for (int r = Math.Max(-n, -q - n); r <= Math.Min(n, -q + n); r++)
            {
                var t = new Tile { q = q, r = r };
                int d = t.Distance;
                if (d == 0) { t.kind = TileKind.Home; t.state = TileState.Held; }
                else if (d == 1) { int i = Next(s, first.Count); t.kind = first[i]; first.RemoveAt(i); }
                else t.kind = random[Next(s, random.Length)];
                s.tiles.Add(t);
            }
            Guard(s, 2, TileKind.RaiderCamp, 5);
            Guard(s, 3, TileKind.RaiderCamp, 12);
            Guard(s, 3, TileKind.RaiderCamp, 14);
            Guard(s, 4, TileKind.RivalCitadel, Balance.CitadelGuard);
            s.tiles.First(t => t.kind == TileKind.RivalCitadel).rival = true;
            return s;
        }

        static void Guard(GameState s, int ring, TileKind kind, double strength)
        {
            var options = s.tiles.Where(t => t.Distance == ring && t.guard <= 0).ToList();
            var pick = options[Next(s, options.Count)];
            pick.kind = kind;
            pick.guard = strength;
        }

        static int Next(GameState s, int bound)
        {
            uint x = s.rng;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            s.rng = x;
            return (int)(x % (uint)bound);
        }

        // ---------- Derived values ----------

        public int LighthouseLevel => S.plots[0].level;
        public double Cap => Balance.Cap(LighthouseLevel);
        public int HeldCount => S.tiles.Count(t => t.state == TileState.Held);
        public bool Storming => S.stormLeft > 0;
        public bool LampOut => Get(Res.Oil) <= 0;
        public bool Starving => Get(Res.Food) <= 0;
        public int LevelOf(BuildingKind kind) => S.plots.Where(p => p.kind == kind).Select(p => p.level).DefaultIfEmpty(0).Max();
        int TotalLevels(BuildingKind kind) => S.plots.Where(p => p.kind == kind).Sum(p => p.level);
        public int Population => 6 + 4 * TotalLevels(BuildingKind.Houses);
        public int Jobs => S.plots.Where(p => Balance.Produces(p.kind, out _)).Sum(p => 2 * p.level);
        public int TroopCap => 15 * TotalLevels(BuildingKind.Barracks);
        public double Power => S.troops * (1 + 0.1 * Math.Max(0, LevelOf(BuildingKind.Barracks) - 1));
        public double Get(Res r) => S.res[(int)r];

        public double Efficiency
        {
            get
            {
                double e = Jobs == 0 ? 1 : Math.Min(1, (double)Population / Jobs);
                if (LampOut) e *= 0.6;
                if (Starving) e *= 0.6;
                return e;
            }
        }

        public double OilUse
        {
            get
            {
                double use = 0.05 * LighthouseLevel + 0.04 * (HeldCount - 1);
                return Storming ? use * Balance.StormOilFactor(S.stormsSurvived) : use;
            }
        }

        /// <summary>Net change per second.</summary>
        public double Rate(Res res)
        {
            // The harbour's trickle ignores penalties, so a collapsed city can always recover.
            double made = 0;
            foreach (var p in S.plots)
                if (Balance.Produces(p.kind, out var r) && r == res) made += Balance.Output(p.kind, p.level);
            foreach (var t in S.tiles)
                if (t.state == TileState.Held && Balance.Yields(t.kind, out var r) && r == res) made += Balance.TileOutput;
            made *= Efficiency;
            switch (res)
            {
                case Res.Food: return made + 0.15 - 0.02 * Population - 0.01 * S.troops;
                case Res.Timber: return made + 0.2;
                case Res.Oil: return made + 0.05 - OilUse;
                default: return made;
            }
        }

        public Quest CurrentQuest => S.questIndex < Quests.All.Length ? Quests.All[S.questIndex] : null;

        IEnumerable<Tile> Neighbours(Tile a) =>
            S.tiles.Where(b => b != a && (Math.Abs(a.q - b.q) + Math.Abs(a.r - b.r) + Math.Abs(a.q + a.r - b.q - b.r)) / 2 == 1);

        // ---------- City commands ----------

        public string CheckBuild(int plot, BuildingKind kind)
        {
            var p = S.plots[plot];
            if (p.kind == BuildingKind.None && (kind == BuildingKind.None || kind == BuildingKind.Lighthouse)) return "Choose a building";
            if (p.kind != BuildingKind.None && p.kind != kind) return "This plot is taken";
            int level = p.level + 1;
            if (level > Balance.MaxLevel) return "Already at the highest level";
            if (plot != 0 && level > LighthouseLevel) return "Upgrade the Lighthouse first";
            if (S.buildPlot >= 0) return "Your builders are busy";
            return CheckCost(0, Balance.TimberCost(kind, level), 0, Balance.IronCost(kind, level));
        }

        public string Build(int plot, BuildingKind kind)
        {
            var error = CheckBuild(plot, kind);
            if (error != null) return error;
            int level = S.plots[plot].level + 1;
            Pay(0, Balance.TimberCost(kind, level), 0, Balance.IronCost(kind, level));
            S.buildPlot = plot;
            S.buildKind = kind;
            S.buildLeft = S.buildTotal = Balance.BuildTime(kind, level);
            return null;
        }

        public string CheckTrain()
        {
            if (TroopCap == 0) return "Build a Barracks first";
            if (S.training > 0) return "Already training";
            if (S.troops + Balance.SquadSize > TroopCap) return "Barracks are full";
            return CheckCost(Balance.SquadFood, 0, 0, Balance.SquadIron);
        }

        public string Train()
        {
            var error = CheckTrain();
            if (error != null) return error;
            Pay(Balance.SquadFood, 0, 0, Balance.SquadIron);
            S.training = Balance.SquadSize;
            S.trainLeft = S.trainTotal = Balance.SquadTime;
            return null;
        }

        public int FinishCost => S.buildPlot < 0 || S.buildLeft <= Balance.FreeFinishSeconds ? 0 : (int)Math.Ceiling(S.buildLeft / Balance.SecondsPerGlint);

        public string FinishBuild()
        {
            if (S.buildPlot < 0) return "Nothing is being built";
            if (S.glints < FinishCost) return "Not enough glints";
            S.glints -= FinishCost;
            CompleteBuild();
            return null;
        }

        // ---------- Map commands ----------

        public string CheckMission(MissionKind kind, int index)
        {
            var t = S.tiles[index];
            if (S.mission != MissionKind.None) return "Your ship is at sea";
            switch (kind)
            {
                case MissionKind.Scout:
                    if (t.state != TileState.Hidden) return "Already scouted";
                    if (Neighbours(t).All(n => n.state == TileState.Hidden)) return "Too deep in the mist";
                    return CheckCost(Balance.ScoutFood(t.Distance), 0, 0, 0);
                case MissionKind.Beacon:
                    if (t.state != TileState.Scouted) return t.state == TileState.Held ? "Already yours" : "Scout it first";
                    if (t.guard > 0) return "Defeat the defenders first";
                    if (Neighbours(t).All(n => n.state != TileState.Held)) return "Must touch your territory";
                    return CheckCost(0, Balance.BeaconTimber(HeldCount), Balance.BeaconOil, 0);
                case MissionKind.Attack:
                    if (t.state != TileState.Scouted) return "Scout it first";
                    if (t.guard <= 0) return "Nobody to fight here";
                    if (Neighbours(t).All(n => n.state != TileState.Held)) return "Must touch your territory";
                    return S.troops == 0 ? "Train marines first" : null;
                default: return "Choose an order";
            }
        }

        public string Send(MissionKind kind, int index)
        {
            var error = CheckMission(kind, index);
            if (error != null) return error;
            int d = S.tiles[index].Distance;
            if (kind == MissionKind.Scout) Pay(Balance.ScoutFood(d), 0, 0, 0);
            if (kind == MissionKind.Beacon) Pay(0, Balance.BeaconTimber(HeldCount), Balance.BeaconOil, 0);
            S.mission = kind;
            S.missionTile = index;
            S.missionLeft = S.missionTotal = Balance.MissionTime(kind, d);
            return null;
        }

        // ---------- Rewards ----------

        public string ClaimQuest()
        {
            var quest = CurrentQuest;
            if (quest == null || !quest.Done(this)) return "Not finished yet";
            S.glints += quest.Glints;
            Add(Res.Timber, 30);
            Add(Res.Food, 20);
            S.questIndex++;
            return null;
        }

        public bool GiftReady(long nowUnix) => nowUnix - S.lastGiftUnix >= Balance.GiftEverySeconds;

        public string ClaimGift(long nowUnix)
        {
            if (!GiftReady(nowUnix)) return "Come back tomorrow";
            S.lastGiftUnix = nowUnix;
            S.glints += Balance.GiftGlints;
            return null;
        }

        // ---------- Time ----------

        public void Tick(double dt)
        {
            // Small steps keep the result independent of frame rate and of test speed.
            while (dt > 0)
            {
                double step = Math.Min(dt, 0.25);
                Step(step);
                dt -= step;
            }
        }

        void Step(double dt)
        {
            S.clock += dt;
            var rates = new double[4];
            for (int i = 0; i < 4; i++) rates[i] = Rate((Res)i);
            for (int i = 0; i < 4; i++) Add((Res)i, rates[i] * dt);
            Timers(dt);
            Weather(dt);
            Lamp(dt);
            Rival(dt);
        }

        void Timers(double dt)
        {
            if (S.buildPlot >= 0 && (S.buildLeft -= dt) <= 0) CompleteBuild();
            if (S.training > 0 && (S.trainLeft -= dt) <= 0) { S.troops += S.training; S.training = 0; Message("Marines ready"); }
            if (S.mission != MissionKind.None && (S.missionLeft -= dt) <= 0) CompleteMission();
        }

        void Weather(double dt)
        {
            if (Storming)
            {
                S.stormLeft -= dt;
                if (S.stormLeft > 0) return;
                S.stormLeft = 0;
                S.stormIn = Balance.StormEvery;
                S.stormsSurvived++;
                Message("The storm has passed");
                RaidersStrike();
            }
            else if ((S.stormIn -= dt) <= 0)
            {
                S.stormIn = 0;
                S.stormLeft = Balance.StormLasts;
                Message("Storm! Beacons burn far more oil");
            }
        }

        void Lamp(double dt)
        {
            if (!LampOut) { S.dimTimer = 0; return; }
            if ((S.dimTimer += dt) < Balance.DimEvery) return;
            S.dimTimer = 0;
            var lost = S.tiles.Where(t => t.state == TileState.Held && t.kind != TileKind.Home).OrderByDescending(t => t.Distance).FirstOrDefault();
            if (lost == null) return;
            lost.state = TileState.Scouted;
            Message("Out of oil: a beacon went dark");
        }

        void RaidersStrike()
        {
            var camp = S.tiles.Where(t => t.kind == TileKind.RaiderCamp && t.guard > 0 && Neighbours(t).Any(n => n.state == TileState.Held))
                .OrderByDescending(t => t.guard).FirstOrDefault();
            if (camp == null) return;
            bool home = S.mission != MissionKind.Attack;
            if (home && Power >= camp.guard * 0.5) { Message("Your marines drove off raiders"); return; }
            for (int i = 0; i < 4; i++) S.res[i] *= 0.85;
            Message("Raiders stole 15% of your stores");
        }

        void Rival(double dt)
        {
            if (S.won || (S.rivalTimer -= dt) > 0) return;
            S.rivalTimer = Balance.RivalEvery;
            var claimed = S.tiles.Where(t => t.rival).ToList();
            if (claimed.Count > Balance.RivalMaxTiles) return;
            var options = claimed.SelectMany(Neighbours).Where(t => !t.rival && t.guard <= 0 && t.state != TileState.Held).Distinct().ToList();
            if (options.Count == 0) return;
            var pick = options[Next(S, options.Count)];
            pick.rival = true;
            pick.guard = Balance.RivalGuard;
            if (pick.state != TileState.Hidden) Message("The rival city claimed an island");
        }

        void CompleteBuild()
        {
            var p = S.plots[S.buildPlot];
            p.kind = S.buildKind;
            p.level++;
            S.buildPlot = -1;
            S.buildLeft = 0;
            Message("Construction complete");
        }

        void CompleteMission()
        {
            var t = S.tiles[S.missionTile];
            var kind = S.mission;
            S.mission = MissionKind.None;
            S.missionTile = -1;
            if (kind == MissionKind.Scout)
            {
                t.state = TileState.Scouted;
                S.scouted++;
                Message("The mist parts");
            }
            else if (kind == MissionKind.Beacon)
            {
                if (t.guard > 0)
                {
                    Add(Res.Timber, Balance.BeaconTimber(HeldCount));
                    Add(Res.Oil, Balance.BeaconOil);
                    Message("The rival got there first");
                    return;
                }
                t.state = TileState.Held;
                if (t.kind == TileKind.Ruins && !t.looted)
                {
                    t.looted = true;
                    S.glints += 3;
                    Add(Res.Iron, 40);
                    Message("Ruins searched: +40 iron, +3 glints");
                }
                else Message("Beacon lit");
            }
            else Fight(t);
        }

        void Fight(Tile t)
        {
            double power = Power;
            if (power < t.guard)
            {
                t.guard = Math.Max(1, t.guard - power * 0.4);
                S.troops -= (int)Math.Ceiling(S.troops * 0.5);
                Message("Defeated, but the defenders are weakened");
                return;
            }
            S.troops -= (int)Math.Floor(S.troops * 0.5 * Math.Pow(t.guard / power, 1.5));
            t.guard = 0;
            t.rival = false;
            Add(Res.Iron, 40);
            Add(Res.Timber, 60);
            if (t.kind == TileKind.RaiderCamp) S.campsCleared++;
            if (t.kind == TileKind.RivalCitadel)
            {
                S.won = true;
                foreach (var other in S.tiles.Where(o => o.rival)) { other.rival = false; other.guard = 0; }
                Message("The rival citadel has fallen!");
            }
            else Message("Victory: +60 timber, +40 iron");
        }

        /// <summary>Time away finishes timers and earns part of the income. It never costs the player anything.</summary>
        public double Offline(double seconds)
        {
            if (seconds <= 0) return 0;
            double paid = Math.Min(seconds, Balance.OfflineCapSeconds);
            var gains = new double[4];
            for (int i = 0; i < 4; i++) gains[i] = Math.Max(0, Rate((Res)i)) * paid * Balance.OfflineRate;
            for (int i = 0; i < 4; i++) Add((Res)i, gains[i]);
            Timers(seconds);
            return paid;
        }

        // ---------- Stores ----------

        void Add(Res r, double amount) => S.res[(int)r] = Math.Max(0, Math.Min(Cap, S.res[(int)r] + amount));

        string CheckCost(double food, double timber, double oil, double iron)
        {
            if (Get(Res.Food) < food) return "Not enough food";
            if (Get(Res.Timber) < timber) return "Not enough timber";
            if (Get(Res.Oil) < oil) return "Not enough oil";
            return Get(Res.Iron) < iron ? "Not enough iron" : null;
        }

        void Pay(double food, double timber, double oil, double iron)
        {
            S.res[0] -= food; S.res[1] -= timber; S.res[2] -= oil; S.res[3] -= iron;
        }
    }
}
