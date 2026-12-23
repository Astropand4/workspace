using System;

namespace Lanternreach.Core
{
    public sealed class Quest
    {
        public readonly string Text;
        public readonly int Glints;
        public readonly Func<Sim, bool> Done;
        public Quest(string text, int glints, Func<Sim, bool> done) { Text = text; Glints = glints; Done = done; }
    }

    /// <summary>The quest chain doubles as the tutorial. Append only: saves store the index.</summary>
    public static class Quests
    {
        public static readonly Quest[] All =
        {
            new Quest("Build a Fishery to feed your people", 3, s => s.LevelOf(BuildingKind.Fishery) >= 1),
            new Quest("Build a Sawmill", 3, s => s.LevelOf(BuildingKind.Sawmill) >= 1),
            new Quest("Build an Oil Press to keep the lamp lit", 3, s => s.LevelOf(BuildingKind.OilPress) >= 1),
            new Quest("Scout an island in the mist", 3, s => s.S.scouted >= 1),
            new Quest("Light a beacon on a scouted island", 5, s => s.HeldCount >= 2),
            new Quest("Upgrade the Lighthouse to level 2", 5, s => s.LighthouseLevel >= 2),
            new Quest("Build a Mine", 4, s => s.LevelOf(BuildingKind.Mine) >= 1),
            new Quest("Survive a storm", 5, s => s.S.stormsSurvived >= 1),
            new Quest("Build a Barracks", 4, s => s.LevelOf(BuildingKind.Barracks) >= 1),
            new Quest("Train 10 marines", 5, s => s.S.troops >= 10),
            new Quest("Clear a raider camp", 8, s => s.S.campsCleared >= 1),
            new Quest("Hold 8 islands", 8, s => s.HeldCount >= 8),
            new Quest("Upgrade the Lighthouse to level 4", 10, s => s.LighthouseLevel >= 4),
            new Quest("Capture the rival citadel", 25, s => s.S.won),
        };
    }
}
