using System;
using System.Collections.Generic;

namespace Lanternreach.Core
{
    public enum Res { Food, Timber, Oil, Iron }

    public enum BuildingKind { None, Lighthouse, Houses, Fishery, Sawmill, OilPress, Mine, Barracks }

    public enum TileKind { Home, Barren, Forest, FishingGround, OilGrove, IronRocks, Ruins, RaiderCamp, RivalCitadel }

    public enum TileState { Hidden, Scouted, Held }

    public enum MissionKind { None, Scout, Beacon, Attack }

    [Serializable]
    public class Plot
    {
        public BuildingKind kind;
        public int level;
    }

    [Serializable]
    public class Tile
    {
        public int q, r;
        public TileKind kind;
        public TileState state;
        public double guard;   // Defending strength; the tile must be cleared before a beacon can be lit.
        public bool rival;     // Claimed by the rival citadel.
        public bool looted;    // Ruins pay out once.

        public int Distance => (Math.Abs(q) + Math.Abs(r) + Math.Abs(q + r)) / 2;
    }

    /// <summary>Everything that is saved. Public fields only, so Unity's JsonUtility can serialize it.</summary>
    [Serializable]
    public class GameState
    {
        public int version = 1;
        public uint rng = 1;
        public double clock;

        public double[] res = new double[4];
        public int glints;
        public int troops;

        public List<Plot> plots = new List<Plot>();
        public int buildPlot = -1;
        public BuildingKind buildKind;
        public double buildLeft, buildTotal;

        public int training;
        public double trainLeft, trainTotal;

        public List<Tile> tiles = new List<Tile>();
        public MissionKind mission;
        public int missionTile = -1;
        public double missionLeft, missionTotal;

        public double stormIn, stormLeft;
        public int stormsSurvived;
        public double dimTimer;
        public double rivalTimer;

        public int questIndex;
        public int scouted, campsCleared;
        public bool won;

        public long lastSeenUnix;
        public long lastGiftUnix;
    }
}
