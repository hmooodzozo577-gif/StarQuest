using System.Collections.Generic;
using UnityEngine;

namespace StarQuest.EditorTools
{
    /// <summary>
    /// Level design data for the single continuous level (three connected regions).
    /// Units: 1 tile = 1 world unit. "top" is the walkable surface height.
    /// Player: 4.2 units/s run, jump ~2.45 units high (~3.2 units long on flat ground), so the layout
    /// uses steps of at most +2, uphill gaps of at most 2 and level gaps of at most 3
    /// (verified against the real physics by LevelDesignTests).
    /// </summary>
    public static class LevelLayout
    {
        public struct Block
        {
            public string theme; public int x0, x1, top, bottom;
            public Block(string theme, int x0, int x1, int top, int bottom) { this.theme = theme; this.x0 = x0; this.x1 = x1; this.top = top; this.bottom = bottom; }
        }

        public struct StarSpot { public string id; public bool golden; public Vector2 pos; }
        public struct EnemySpot { public bool mushroom; public float x, y, minX, maxX, speed; }
        public struct SpikeSpot { public float x, y; public int width; }
        public struct Mover { public string theme; public Vector2 origin, offsetB; public float speed, wait; }
        public struct Prompt { public string key; public Vector2 pos; }
        public struct Decor { public string sprite; public Vector2 pos; public float scale; public int order; public bool flip; }

        public const int GroundBottom = -7;
        public const float LevelMinX = -6f, LevelMaxX = 272f;
        public const float KillY = -8f;
        public const float CavernsStartX = 84f, GatewayStartX = 170f;
        public static readonly Vector2 PlayerSpawn = new Vector2(0f, 0.05f);
        public static readonly Vector2 CheckpointPos = new Vector2(88f, 0f);
        public static readonly Vector2 PortalPos = new Vector2(266f, 5f);

        static Block G(string t, int x0, int x1, int top) => new Block(t, x0, x1, top, GroundBottom);
        static Block F(string t, int x0, int x1, int top, int thick) => new Block(t, x0, x1, top, top - thick);
        static Block C(string t, int x0, int x1, int bottom) => new Block(t, x0, x1, 17, bottom);

        public static List<Block> Terrain() => new List<Block>
        {
            // ---- Zone 1: Starlight Meadows (easy)
            G("meadow", -8, 24, 0), G("meadow", 11, 15, 1), F("meadow", 17, 21, 3, 1),
            G("meadow", 26, 50, 0), G("meadow", 38, 42, 1), F("meadow", 43, 47, 3, 1), F("meadow", 48, 50, 5, 1),
            G("meadow", 52, 84, 0),
            // ---- Zone 2: Crystal Caverns (medium)
            G("cave", 84, 96, 0),
            G("cave", 108, 122, 0), G("cave", 108, 111, 1), F("cave", 112, 116, 3, 1),
            G("cave", 124, 140, 0), G("cave", 132, 140, 4), F("cave", 124, 127, 6, 1),
            G("cave", 140, 145, 2), G("cave", 145, 172, 0),
            C("cave", 84, 118, 8), C("cave", 118, 142, 11), C("cave", 142, 168, 8),
            // ---- Zone 3: Celestial Gateway (medium-hard)
            // (gaps between ruins are 2 units since the run speed was reduced to 4.2 units/s)
            F("ruins", 174, 179, 1, 2), F("ruins", 181, 185, 2, 2), F("ruins", 187, 193, 1, 2), F("ruins", 195, 198, 3, 2),
            F("ruins", 210, 216, 3, 2), F("ruins", 218, 224, 4, 2), F("ruins", 226, 231, 3, 2),
            F("ruins", 237, 240, 7, 1), F("ruins", 238, 245, 3, 2), F("ruins", 247, 252, 4, 2), F("ruins", 254, 274, 5, 3),
        };

        static StarSpot S(string id, float x, float y) => new StarSpot { id = id, golden = false, pos = new Vector2(x, y) };
        static StarSpot Gd(string id, float x, float y) => new StarSpot { id = id, golden = true, pos = new Vector2(x, y) };

        public static List<StarSpot> Stars() => new List<StarSpot>
        {
            S("star_01", 6f, 0.9f), S("star_02", 13f, 2.9f), S("star_03", 19f, 3.9f), S("star_04", 34f, 0.9f), S("star_05", 45f, 3.9f),
            Gd("golden_01", 49f, 5.9f),
            S("star_06", 92f, 2.4f), S("star_07", 102f, 2.9f), S("star_08", 114f, 3.9f), S("star_09", 137f, 4.9f), S("star_10", 156f, 2.6f),
            Gd("golden_02", 125.5f, 6.9f),
            S("star_11", 177f, 1.9f), S("star_12", 183f, 3.9f), S("star_13", 196.5f, 3.9f), S("star_14", 215f, 3.9f), S("star_15", 221.5f, 6.0f), S("star_16", 243f, 3.9f),
            Gd("golden_03", 238.5f, 7.9f),
        };

        public static List<EnemySpot> Enemies() => new List<EnemySpot>
        {
            new EnemySpot { mushroom = false, x = 19f, y = 0f, minX = 16f, maxX = 23f, speed = 1.6f },
            new EnemySpot { mushroom = false, x = 114f, y = 0f, minX = 111.6f, maxX = 116.6f, speed = 2.0f },
            new EnemySpot { mushroom = true, x = 136f, y = 4f, minX = 132.5f, maxX = 139.5f, speed = 1.1f },
            new EnemySpot { mushroom = true, x = 162f, y = 0f, minX = 159.5f, maxX = 166f, speed = 1.2f },
            new EnemySpot { mushroom = false, x = 190.5f, y = 1f, minX = 188.6f, maxX = 192.4f, speed = 1.7f },
            // patrol leaves a safe spot at each end of the ruin, so the player can wait for the lift
            new EnemySpot { mushroom = true, x = 228.3f, y = 3f, minX = 227.2f, maxX = 229.4f, speed = 1.0f },
        };

        public static List<SpikeSpot> Spikes() => new List<SpikeSpot>
        {
            new SpikeSpot { x = 30.5f, y = 0f, width = 1 },
            new SpikeSpot { x = 119.5f, y = 0f, width = 2 },
            new SpikeSpot { x = 150f, y = 0f, width = 2 },
            new SpikeSpot { x = 156f, y = 0f, width = 2 },
            new SpikeSpot { x = 221.5f, y = 4f, width = 1 },
        };

        /// <summary>Moving platforms: origin = centre at point A; platform surface = centre.y + 0.25.</summary>
        public static List<Mover> Platforms() => new List<Mover>
        {
            new Mover { theme = "cave", origin = new Vector2(98.5f, -0.25f), offsetB = new Vector2(7f, 0f), speed = 2.2f, wait = 0.6f },
            new Mover { theme = "cave", origin = new Vector2(130f, 0.25f), offsetB = new Vector2(0f, 3.5f), speed = 1.6f, wait = 0.8f },
            new Mover { theme = "ruins", origin = new Vector2(200f, 2.75f), offsetB = new Vector2(7.5f, 0f), speed = 2.4f, wait = 0.6f },
            new Mover { theme = "ruins", origin = new Vector2(234f, 2.75f), offsetB = new Vector2(0f, 4f), speed = 1.6f, wait = 0.9f },
        };

        public static List<Mover> MovingHazards() => new List<Mover>
        {
            new Mover { origin = new Vector2(186f, -1.5f), offsetB = new Vector2(0f, 5f), speed = 2.2f, wait = 0.3f },
            new Mover { origin = new Vector2(213f, 4.35f), offsetB = new Vector2(0f, 3.3f), speed = 1.8f, wait = 0.5f },
        };

        public static List<Prompt> Prompts() => new List<Prompt>
        {
            new Prompt { key = "tutorial.move", pos = new Vector2(1.5f, 2.6f) },
            new Prompt { key = "tutorial.stars", pos = new Vector2(6.5f, 3.4f) },
            new Prompt { key = "tutorial.jump", pos = new Vector2(11.5f, 4.4f) },
            new Prompt { key = "tutorial.enemies", pos = new Vector2(19f, 5.6f) },
            new Prompt { key = "tutorial.gaps", pos = new Vector2(25f, 2.7f) },
            new Prompt { key = "tutorial.spikes", pos = new Vector2(30.5f, 2.6f) },
            new Prompt { key = "tutorial.pause", pos = new Vector2(36.5f, 2.6f) },
            new Prompt { key = "tutorial.golden", pos = new Vector2(46.5f, 7.6f) },
            new Prompt { key = "tutorial.checkpoint", pos = new Vector2(85.5f, 3.2f) },
            new Prompt { key = "tutorial.platforms", pos = new Vector2(94.5f, 3.0f) },
            new Prompt { key = "tutorial.portal", pos = new Vector2(258.5f, 8.6f) },
        };

        static Decor D(string s, float x, float y, float scale = 1f, int order = -30, bool flip = false) =>
            new Decor { sprite = s, pos = new Vector2(x, y), scale = scale, order = order, flip = flip };

        public static List<Decor> Decorations() => new List<Decor>
        {
            // meadows
            D("tree", -3f, 0f, 1.15f), D("bush", 2.8f, 0f, 0.9f, -25), D("grass_tuft", 4.6f, -0.05f, 0.8f, 6), D("flowers", 8.2f, -0.05f, 0.8f, 6),
            D("tree", 9.3f, 0f, 0.95f, -32), D("rock", 16.2f, 0f, 0.8f, -24), D("signpost", 22.6f, 0f, 0.85f, -22),
            D("grass_tuft", 27.4f, -0.05f, 0.8f, 6), D("tree", 33f, 0f, 1.1f), D("flowers", 39.6f, 0.95f, 0.75f, 6), D("bush", 41f, 1f, 0.8f, -25),
            D("grass_tuft", 53.5f, -0.05f, 0.8f, 6), D("tree", 56.5f, 0f, 1.2f), D("crate", 60.2f, 0f, 0.85f, -20), D("crate", 61.1f, 0f, 0.7f, -21),
            D("flowers", 64f, -0.05f, 0.8f, 6), D("tree", 67.5f, 0f, 1f, -32), D("bush", 71.5f, 0f, 1f, -25), D("rock", 75f, 0f, 1f, -24),
            D("grass_tuft", 77.5f, -0.05f, 0.8f, 6), D("signpost", 80.5f, 0f, 0.85f, -22), D("mushroom_pink", 82.2f, 0f, 0.9f, -20),
            // caverns
            D("crystal_cyan", 85.6f, 0f, 0.9f, -26), D("mushroom_blue", 90.6f, 0f, 0.9f, -20), D("stalagmite", 93.8f, 0f, 0.9f, -28),
            D("crystal_magenta", 109.4f, 1f, 0.75f, -26), D("mushroom_blue", 117.4f, 0f, 0.8f, -20), D("stalagmite", 121.2f, 0f, 0.8f, -28),
            D("crystal_violet", 125.6f, 0f, 1f, -26), D("crystal_cyan", 134f, 4f, 0.7f, -26), D("mushroom_blue", 138.6f, 4f, 0.8f, -20),
            D("crystal_magenta", 142.5f, 2f, 0.8f, -26), D("stalagmite", 147.5f, 0f, 1f, -28), D("crystal_cyan", 153f, 0f, 0.8f, -26),
            D("mushroom_blue", 158.6f, 0f, 0.9f, -20), D("crystal_violet", 167f, 0f, 1.1f, -26), D("signpost", 170.3f, 0f, 0.85f, -22),
            // gateway
            D("column_broken", 175.7f, 1f, 0.75f, -30), D("lantern_post", 184.3f, 2f, 0.8f, -28), D("column", 192.3f, 1f, 0.7f, -30),
            D("column_broken", 197.3f, 3f, 0.7f, -30), D("broken_arch", 213f, 3f, 0.8f, -34), D("lantern_post", 223.4f, 4f, 0.8f, -28),
            D("column_broken", 230.4f, 3f, 0.7f, -30), D("column", 244.3f, 3f, 0.75f, -30), D("lantern_post", 248.7f, 4f, 0.8f, -28),
            D("column", 256.2f, 5f, 0.9f, -30), D("broken_arch", 261f, 5f, 0.95f, -36), D("lantern_post", 263.2f, 5f, 0.8f, -28),
            D("lantern_post", 269f, 5f, 0.8f, -28), D("column_broken", 271.4f, 5f, 0.9f, -30),
            D("cloud_puff", 180f, -2.4f, 1.3f, -40), D("cloud_puff", 205f, -1.6f, 1.6f, -40), D("cloud_puff", 226f, -2.2f, 1.2f, -40),
            D("cloud_puff", 252f, -1.4f, 1.5f, -40),
        };
    }
}
