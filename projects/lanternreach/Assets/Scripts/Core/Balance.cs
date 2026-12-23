using System;

namespace Lanternreach.Core
{
    /// <summary>All tuning numbers. Timers are short on purpose: a prototype run should fit in one sitting.</summary>
    public static class Balance
    {
        public const int PlotCount = 9;            // Plot 0 is the lighthouse.
        public const int MapRadius = 4;
        public const int MaxLevel = 5;

        public const double StormEvery = 150, StormLasts = 30;
        public const double DimEvery = 20;         // Without oil, one beacon goes dark this often.
        public const double RivalEvery = 120;
        public const int RivalMaxTiles = 6;
        public const double RivalGuard = 8, CitadelGuard = 45;

        public const int SquadSize = 5;
        public const double SquadFood = 40, SquadIron = 15, SquadTime = 10;

        public const double OfflineCapSeconds = 2 * 3600, OfflineRate = 0.5;
        public const long GiftEverySeconds = 20 * 3600;
        public const int GiftGlints = 10;
        public const double FreeFinishSeconds = 5, SecondsPerGlint = 10;

        public static double Cap(int lighthouse) => Math.Floor(250 * Math.Pow(lighthouse, 1.5));

        public static double TimberCost(BuildingKind kind, int level) =>
            Math.Ceiling((kind == BuildingKind.Lighthouse ? 60 : 25) * Math.Pow(level, 1.8));

        public static double IronCost(BuildingKind kind, int level) =>
            level < 3 ? 0 : Math.Ceiling((kind == BuildingKind.Lighthouse ? 20 : 8) * Math.Pow(level, 1.8));

        public static double BuildTime(BuildingKind kind, int level) =>
            (kind == BuildingKind.Lighthouse ? 9 : 5) * Math.Pow(level, 1.6);

        /// <summary>Output per second for producers, before efficiency.</summary>
        public static double Output(BuildingKind kind, int level)
        {
            double scale = Math.Pow(level, 1.25);
            switch (kind)
            {
                case BuildingKind.Fishery: return 0.7 * scale;
                case BuildingKind.Sawmill: return 0.9 * scale;
                case BuildingKind.OilPress: return 0.45 * scale;
                case BuildingKind.Mine: return 0.35 * scale;
                default: return 0;
            }
        }

        public static bool Produces(BuildingKind kind, out Res res)
        {
            switch (kind)
            {
                case BuildingKind.Fishery: res = Res.Food; return true;
                case BuildingKind.Sawmill: res = Res.Timber; return true;
                case BuildingKind.OilPress: res = Res.Oil; return true;
                case BuildingKind.Mine: res = Res.Iron; return true;
                default: res = Res.Food; return false;
            }
        }

        public const double TileOutput = 0.25;

        public static bool Yields(TileKind kind, out Res res)
        {
            switch (kind)
            {
                case TileKind.FishingGround: res = Res.Food; return true;
                case TileKind.Forest: res = Res.Timber; return true;
                case TileKind.OilGrove: res = Res.Oil; return true;
                case TileKind.IronRocks: res = Res.Iron; return true;
                default: res = Res.Food; return false;
            }
        }

        public static double ScoutFood(int distance) => 10 + 5 * distance;
        public static double BeaconTimber(int held) => 20 + 10 * held;
        public static double BeaconOil => 15;
        public static double MissionTime(MissionKind kind, int distance) => (kind == MissionKind.Beacon ? 3 : 4) + 2 * distance;
        public static double StormOilFactor(int survived) => Math.Min(4, 2 + 0.25 * survived);
    }
}
