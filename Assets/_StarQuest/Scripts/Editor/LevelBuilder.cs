using System.Collections.Generic;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Enemies;
using StarQuest.Gameplay;
using StarQuest.Localization;
using StarQuest.Player;
using StarQuest.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static StarQuest.EditorTools.UIFactory;

namespace StarQuest.EditorTools
{
    /// <summary>Builds the StarQuestLevel scene from <see cref="LevelLayout"/>.</summary>
    public static class LevelBuilder
    {
        public class Prefabs
        {
            public GameObject player, blob, mushroom, star, golden, spikes, spikeBall, checkpoint, portal, prompt;
            public Dictionary<string, GameObject> platforms;
            public GameObject scorePopup;
            public Dictionary<string, Dictionary<string, Tile>> tiles;
        }

        private const float RefCamY = 3.5f;

        public static void Build(Prefabs pf)
        {
            var scene = MenuScenesBuilder.NewScene(SceneNames.Level);
            var refs = PrefabFactory.R;

            // ---------------------------------------------------------------- camera
            var cam = MenuScenesBuilder.MenuCamera(5.4f);
            cam.backgroundColor = new Color(0.08f, 0.05f, 0.2f);
            var camCtrl = cam.gameObject.AddComponent<CameraController>();
            EU.Set(camCtrl, "levelBounds", new Rect(LevelLayout.LevelMinX, -3f, LevelLayout.LevelMaxX - LevelLayout.LevelMinX, 19f));
            PrefabFactory.Particles("AmbientMotes", cam.transform, refs.dotAdd, new PrefabFactory.PS
            {
                rate = 7f, lifetime = new Vector2(3f, 6f), speed = new Vector2(0.05f, 0.25f), size = new Vector2(0.05f, 0.14f),
                colorA = new Color(1f, 0.92f, 0.65f, 0.7f), colorB = new Color(0.75f, 0.85f, 1f, 0.6f), box = new Vector3(24f, 13f, 0f),
                loop = true, fadeOut = true, duration = 5f, worldSpace = true, velocity = new Vector3(0.15f, 0.25f, 0f)
            }, 45, new Vector3(0, 0, 10));

            // ---------------------------------------------------------------- terrain
            var grid = new GameObject("Grid").AddComponent<Grid>();
            var tmGo = EU.Go("Terrain", grid.transform);
            tmGo.layer = EU.Layer("Ground");
            var tilemap = tmGo.AddComponent<Tilemap>();
            var tr = tmGo.AddComponent<TilemapRenderer>();
            tr.sortingOrder = 0;
            tr.mode = TilemapRenderer.Mode.Chunk;
            var trb = tmGo.AddComponent<Rigidbody2D>();
            trb.bodyType = RigidbodyType2D.Static;
            var tcol = tmGo.AddComponent<TilemapCollider2D>();
            tcol.compositeOperation = Collider2D.CompositeOperation.Merge;
            var comp = tmGo.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            PlaceTiles(tilemap, pf.tiles);
            tilemap.CompressBounds();
            tcol.ProcessTilemapChanges();
            comp.GenerateGeometry(); // bake the merged outline into the scene
            Debug.Log("[StarQuest] Terrain composite: " + comp.pathCount + " paths, " + comp.shapeCount + " shapes.");
            tmGo.AddComponent<TerrainColliderGuard>();
            EditorUtility.SetDirty(tilemap);

            // boundaries & kill zone
            var bounds = EU.Go("LevelBounds");
            Wall(bounds.transform, "LeftWall", LevelLayout.LevelMinX - 0.5f);
            Wall(bounds.transform, "RightWall", LevelLayout.LevelMaxX + 0.5f);
            var kill = EU.Go("KillZone", bounds.transform, new Vector3((LevelLayout.LevelMinX + LevelLayout.LevelMaxX) / 2f, LevelLayout.KillY, 0));
            kill.layer = EU.Layer("Trigger");
            var kcol = kill.AddComponent<BoxCollider2D>();
            kcol.isTrigger = true;
            kcol.size = new Vector2(LevelLayout.LevelMaxX - LevelLayout.LevelMinX + 20f, 2f);
            kill.AddComponent<KillZone>();

            // ---------------------------------------------------------------- backgrounds
            var bgRoot = EU.Go("Backgrounds");
            var meadows = EU.Go("Meadows", bgRoot.transform);
            var caverns = EU.Go("Caverns", bgRoot.transform);
            var gateway = EU.Go("Gateway", bgRoot.transform);
            float midMeadows = 40f, midCaverns = 127f, midGateway = 222f;

            Sky(meadows.transform, "Backgrounds/sky_meadows.png", -1000, cam.transform);
            Layer(meadows.transform, "Stars", "Backgrounds/stars.png", new Vector2(0.98f, 0.98f), 1.6f, 1.6f, -999, midMeadows, cam.transform);
            Single(meadows.transform, "Moon", "Backgrounds/moon.png", new Vector2(0.97f, 0.97f), new Vector2(6.5f, 3.3f), 0.9f, -998, midMeadows, cam.transform);
            Layer(meadows.transform, "CloudsFar", "Backgrounds/clouds_far.png", new Vector2(0.9f, 0.9f), -0.6f, 1.4f, -997, midMeadows, cam.transform, new Color(1, 1, 1, 0.8f));
            Layer(meadows.transform, "Islands", "Backgrounds/islands_far.png", new Vector2(0.82f, 0.85f), 0.6f, 1.3f, -996, midMeadows, cam.transform);
            Layer(meadows.transform, "HillsFar", "Backgrounds/hills_far.png", new Vector2(0.68f, 0.8f), -1.9f, 1.25f, -995, midMeadows, cam.transform);
            Layer(meadows.transform, "HillsMid", "Backgrounds/hills_mid.png", new Vector2(0.5f, 0.7f), -2.7f, 1.25f, -994, midMeadows, cam.transform);

            Sky(caverns.transform, "Backgrounds/sky_caverns.png", -900, cam.transform);
            Layer(caverns.transform, "CaveFar", "Backgrounds/cave_far.png", new Vector2(0.85f, 0.9f), 0f, 2.2f, -899, midCaverns, cam.transform);
            Layer(caverns.transform, "CaveMid", "Backgrounds/cave_mid.png", new Vector2(0.62f, 0.85f), 0.2f, 2.6f, -898, midCaverns, cam.transform);

            Sky(gateway.transform, "Backgrounds/sky_gateway.png", -800, cam.transform);
            Layer(gateway.transform, "Stars", "Backgrounds/stars.png", new Vector2(0.98f, 0.98f), 2.2f, 1.6f, -799, midGateway, cam.transform, new Color(1, 1, 1, 0.75f));
            Single(gateway.transform, "Moon", "Backgrounds/moon.png", new Vector2(0.97f, 0.97f), new Vector2(-6f, 3.4f), 0.75f, -798, midGateway, cam.transform);
            Single(gateway.transform, "Castle", "Backgrounds/castle_island.png", new Vector2(0.93f, 0.95f), new Vector2(7f, 1.6f), 0.55f, -797, 262f, cam.transform);
            Layer(gateway.transform, "CloudsFar", "Backgrounds/clouds_far.png", new Vector2(0.9f, 0.9f), -0.2f, 1.4f, -796, midGateway, cam.transform, new Color(1f, 0.92f, 1f, 0.75f));
            Layer(gateway.transform, "Ruins", "Backgrounds/ruins_far.png", new Vector2(0.75f, 0.85f), -0.9f, 1.5f, -795, midGateway, cam.transform);
            Layer(gateway.transform, "CloudSeaFar", "Backgrounds/cloud_sea.png", new Vector2(0.55f, 0.7f), -4.2f, 1.5f, -794, midGateway, cam.transform, new Color(0.92f, 0.88f, 1f, 1f));
            Layer(gateway.transform, "CloudSeaNear", "Backgrounds/cloud_sea.png", new Vector2(0.35f, 0.6f), -5.4f, 1.8f, -793, midGateway, cam.transform);

            var blender = bgRoot.AddComponent<BackgroundZoneBlender>();
            {
                var so = new SerializedObject(blender);
                so.FindProperty("cameraTransform").objectReferenceValue = cam.transform;
                var groups = so.FindProperty("groups");
                groups.arraySize = 3;
                var data = new (string, float, Transform)[] { ("Meadows", -100f, meadows.transform), ("Caverns", LevelLayout.CavernsStartX, caverns.transform), ("Gateway", LevelLayout.GatewayStartX, gateway.transform) };
                for (int i = 0; i < 3; i++)
                {
                    var g = groups.GetArrayElementAtIndex(i);
                    g.FindPropertyRelative("name").stringValue = data[i].Item1;
                    g.FindPropertyRelative("startX").floatValue = data[i].Item2;
                    g.FindPropertyRelative("root").objectReferenceValue = data[i].Item3;
                }
                so.FindProperty("blendWidth").floatValue = 14f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---------------------------------------------------------------- decorations
            var decorRoot = EU.Go("Decorations");
            foreach (var d in LevelLayout.Decorations())
            {
                var sr = PrefabFactory.NewSprite(d.sprite, decorRoot.transform, EU.Sprite("Environment/Props/" + d.sprite + ".png"), d.order, d.pos, d.scale);
                sr.flipX = d.flip;
                if (d.sprite.StartsWith("crystal") || d.sprite.StartsWith("mushroom") || d.sprite == "lantern_post")
                {
                    var c = d.sprite.Contains("magenta") || d.sprite.Contains("pink") ? new Color(1f, 0.45f, 0.85f, 0.45f)
                        : d.sprite.Contains("violet") ? new Color(0.7f, 0.55f, 1f, 0.45f)
                        : d.sprite == "lantern_post" ? new Color(1f, 0.8f, 0.4f, 0.5f) : new Color(0.45f, 0.95f, 1f, 0.45f);
                    var glow = PrefabFactory.Glow(sr.transform, c, 2.6f, d.order - 1, new Vector3(0, d.sprite == "lantern_post" ? 1.5f : 0.6f, 0));
                    glow.gameObject.AddComponent<PulseGlow>();
                }
                if (d.sprite == "cloud_puff")
                {
                    var bob = sr.gameObject.AddComponent<Bobbing>();
                    EU.Set(bob, "amplitude", new Vector3(0.4f, 0.15f, 0f));
                    EU.Set(bob, "speed", 0.4f);
                    EU.Set(bob, "useUnscaledTime", false);
                }
            }

            // ---------------------------------------------------------------- player
            var player = (GameObject)PrefabUtility.InstantiatePrefab(pf.player);
            player.transform.position = LevelLayout.PlayerSpawn;
            var pc = player.GetComponent<PlayerController>();
            var ph = player.GetComponent<PlayerHealth>();
            EU.Set(player.GetComponent<PlayerFeedback>(), "cameraController", camCtrl);
            EU.Set(camCtrl, "target", pc);
            cam.transform.position = new Vector3(4.7f, 3f, -10f);

            // ---------------------------------------------------------------- systems
            var systems = EU.Go("LevelSystems");
            var state = systems.AddComponent<GameStateManager>();
            var collectibles = systems.AddComponent<CollectibleManager>();
            var score = systems.AddComponent<ScoreManager>();
            var checkpoints = systems.AddComponent<CheckpointManager>();
            var zones = systems.AddComponent<ZoneManager>();
            var game = systems.AddComponent<GameManager>();
            var context = systems.AddComponent<LevelContext>();
            var popups = systems.AddComponent<ScorePopupSpawner>();

            // stars
            var starRoot = EU.Go("Stars");
            var starList = new List<StarCollectible>();
            foreach (var s in LevelLayout.Stars())
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(s.golden ? pf.golden : pf.star, starRoot.transform);
                go.name = s.id;
                go.transform.position = s.pos;
                var star = go.GetComponent<StarCollectible>();
                EU.Set(star, "starId", s.id);
                starList.Add(star);
            }
            EU.SetArray(collectibles, "stars", starList.ConvertAll(x => (Object)x));
            EU.Set(collectibles, "config", refs.gameConfig);
            EU.Set(score, "config", refs.gameConfig);
            EU.Set(score, "collectibles", collectibles);
            EU.Set(popups, "scoreManager", score);
            EU.Set(popups, "popupPrefab", pf.scorePopup);

            // enemies
            var enemyRoot = EU.Go("Enemies");
            foreach (var e in LevelLayout.Enemies())
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(e.mushroom ? pf.mushroom : pf.blob, enemyRoot.transform);
                go.transform.position = new Vector3(e.x, e.y, 0);
                var patrol = go.GetComponent<EnemyPatrol>();
                EU.Set(patrol, "leftBound", e.minX);
                EU.Set(patrol, "rightBound", e.maxX);
                EU.Set(patrol, "speed", e.speed);
                EU.Set(patrol, "startMovingRight", ((int)e.x) % 2 == 0);
            }

            // hazards
            var hazardRoot = EU.Go("Hazards");
            foreach (var sp in LevelLayout.Spikes())
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf.spikes, hazardRoot.transform);
                go.transform.position = new Vector3(sp.x, sp.y, 0);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.size = new Vector2(sp.width, 0.5f);
                go.GetComponent<BoxCollider2D>().size = new Vector2(sp.width - 0.2f, 0.3f);
            }
            foreach (var m in LevelLayout.MovingHazards())
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf.spikeBall, hazardRoot.transform);
                go.transform.position = m.origin;
                var mover = go.GetComponent<PathMover>();
                EU.Set(mover, "pointAOffset", Vector2.zero);
                EU.Set(mover, "pointBOffset", m.offsetB);
                EU.Set(mover, "speed", m.speed);
                EU.Set(mover, "waitTime", m.wait);
            }
            var platformRoot = EU.Go("MovingPlatforms");
            foreach (var m in LevelLayout.Platforms())
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf.platforms[m.theme], platformRoot.transform);
                go.transform.position = m.origin;
                var mover = go.GetComponent<MovingPlatform>();
                EU.Set(mover, "pointAOffset", Vector2.zero);
                EU.Set(mover, "pointBOffset", m.offsetB);
                EU.Set(mover, "speed", m.speed);
                EU.Set(mover, "waitTime", m.wait);
            }

            // checkpoint & portal
            var cpGo = (GameObject)PrefabUtility.InstantiatePrefab(pf.checkpoint);
            cpGo.transform.position = LevelLayout.CheckpointPos;
            var cp = cpGo.GetComponent<Checkpoint>();
            EU.SetArray(checkpoints, "checkpoints", new List<Object> { cp });

            var portalGo = (GameObject)PrefabUtility.InstantiatePrefab(pf.portal);
            portalGo.transform.position = LevelLayout.PortalPos;
            var portal = portalGo.GetComponent<PortalController>();
            EU.Set(portal, "collectibles", collectibles);
            EU.Set(portal, "player", pc);

            // tutorial prompts
            var promptRoot = EU.Go("TutorialPrompts");
            foreach (var p in LevelLayout.Prompts())
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf.prompt, promptRoot.transform);
                go.name = p.key;
                go.transform.position = p.pos;
                EU.Set(go.GetComponent<TutorialPrompt>(), "player", player.transform);
                EU.Set(go.GetComponentInChildren<LocalizedText>(), "key", p.key);
            }

            // zones
            {
                var so = new SerializedObject(zones);
                so.FindProperty("player").objectReferenceValue = player.transform;
                var arr = so.FindProperty("zones");
                arr.arraySize = 3;
                var zd = new (string id, string key, float x, MusicId music)[]
                {
                    ("meadows", "zone.meadows", -100f, MusicId.StarlightMeadows),
                    ("caverns", "zone.caverns", LevelLayout.CavernsStartX, MusicId.CrystalCaverns),
                    ("gateway", "zone.gateway", LevelLayout.GatewayStartX, MusicId.CelestialGateway)
                };
                for (int i = 0; i < 3; i++)
                {
                    var z = arr.GetArrayElementAtIndex(i);
                    z.FindPropertyRelative("id").stringValue = zd[i].id;
                    z.FindPropertyRelative("nameKey").stringValue = zd[i].key;
                    z.FindPropertyRelative("startX").floatValue = zd[i].x;
                    z.FindPropertyRelative("music").intValue = (int)zd[i].music;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // game manager & context
            var anim = player.GetComponent<PlayerAnimationController>();
            EU.Set(game, "config", refs.gameConfig);
            EU.Set(game, "stateManager", state);
            EU.Set(game, "player", pc);
            EU.Set(game, "playerHealth", ph);
            EU.Set(game, "playerAnimation", anim);
            EU.Set(game, "collectibles", collectibles);
            EU.Set(game, "score", score);
            EU.Set(game, "checkpoints", checkpoints);
            EU.Set(game, "portal", portal);
            EU.Set(game, "cameraController", camCtrl);
            EU.Set(game, "zones", zones);

            EU.Set(context, "gameManager", game);
            EU.Set(context, "stateManager", state);
            EU.Set(context, "player", pc);
            EU.Set(context, "playerHealth", ph);
            EU.Set(context, "collectibles", collectibles);
            EU.Set(context, "score", score);
            EU.Set(context, "checkpoints", checkpoints);
            EU.Set(context, "portal", portal);
            EU.Set(context, "zones", zones);
            EU.Set(context, "cameraController", camCtrl);

            BuildUI(context);
            MenuScenesBuilder.Save(scene, SceneNames.Level);
        }

        // ---------------------------------------------------------------- terrain helpers

        private static void PlaceTiles(Tilemap tilemap, Dictionary<string, Dictionary<string, Tile>> tiles)
        {
            positions.Clear();
            tileList.Clear();
            var occ = new Dictionary<Vector2Int, string>();
            foreach (var b in LevelLayout.Terrain())
                for (int x = b.x0; x < b.x1; x++)
                    for (int y = b.bottom; y < b.top; y++)
                        occ[new Vector2Int(x, y)] = b.theme;

            foreach (var kv in occ)
            {
                var c = kv.Key;
                bool top = !occ.ContainsKey(c + Vector2Int.up);
                bool bottom = !occ.ContainsKey(c + Vector2Int.down) && c.y > LevelLayout.GroundBottom;
                bool left = !occ.ContainsKey(c + Vector2Int.left);
                bool right = !occ.ContainsKey(c + Vector2Int.right);
                string piece;
                if (top && bottom) piece = left ? "SL" : right ? "SR" : "S";
                else if (top) piece = left ? "TL" : right ? "TR" : "T";
                else if (bottom) piece = left ? "BL" : right ? "BR" : "B";
                else piece = left ? "L" : right ? "R" : "C";
                positions.Add(new Vector3Int(c.x, c.y, 0));
                tileList.Add(tiles[kv.Value][piece]);
            }
            // Batched SetTiles: individual SetTile calls were not applied when run from batch mode.
            tilemap.SetTiles(positions.ToArray(), tileList.ToArray());
            Debug.Log("[StarQuest] Terrain: " + occ.Count + " cells, " + tilemap.GetUsedTilesCount() + " tile types.");
        }

        private static readonly List<Vector3Int> positions = new List<Vector3Int>();
        private static readonly List<TileBase> tileList = new List<TileBase>();

        private static void Wall(Transform parent, string name, float x)
        {
            var go = EU.Go(name, parent, new Vector3(x, 8f, 0));
            go.layer = EU.Layer("Ground");
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 40f);
        }

        // ---------------------------------------------------------------- parallax helpers

        private static void Sky(Transform group, string sprite, int order, Transform cam)
        {
            var sr = PrefabFactory.NewSprite("Sky", group, EU.Sprite(sprite), order);
            sr.transform.localScale = new Vector3(240f, 3.3f, 1f);
            var p = sr.gameObject.AddComponent<ParallaxLayer>();
            p.Configure(cam, Vector2.one);
            sr.transform.position = new Vector3(0, 0, 0);
        }

        /// <summary>Horizontally tiled parallax layer, sized to cover the whole camera range.</summary>
        private static void Layer(Transform group, string name, string sprite, Vector2 factor, float dy, float scale, int order,
            float midX, Transform cam, Color? color = null)
        {
            var s = EU.Sprite(sprite);
            var sr = PrefabFactory.NewSprite(name, group, s, order);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            float camRange = 140f; // camera travel either side of midX covered by this layer
            float width = 2f * (camRange * (1f - factor.x) + 14f);
            sr.size = new Vector2(width / scale, s.bounds.size.y);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.color = color ?? Color.white;
            float startX = midX * (1f - factor.x);
            float startY = RefCamY + dy - RefCamY * factor.y;
            sr.transform.position = new Vector3(startX, startY, 0);
            sr.gameObject.AddComponent<ParallaxLayer>().Configure(cam, factor);
        }

        private static void Single(Transform group, string name, string sprite, Vector2 factor, Vector2 screenOffset, float scale, int order, float refCamX, Transform cam)
        {
            var sr = PrefabFactory.NewSprite(name, group, EU.Sprite(sprite), order, Vector3.zero, scale);
            float startX = refCamX + screenOffset.x - refCamX * factor.x;
            float startY = RefCamY + screenOffset.y - RefCamY * factor.y;
            sr.transform.position = new Vector3(startX, startY, 0);
            sr.gameObject.AddComponent<ParallaxLayer>().Configure(cam, factor);
        }

        // ---------------------------------------------------------------- UI

        private static void BuildUI(LevelContext context)
        {
            var canvas = NewCanvas("LevelCanvas", 20);
            NewEventSystem();
            var ui = canvas.gameObject.AddComponent<UIManager>();

            // HUD
            var hudRoot = NewStretch("HUD", canvas.transform);
            var hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = true;

            var heartsRow = NewRect("Hearts", hudRoot, 0f, 1f, new Vector2(190, -68), new Vector2(300, 96));
            var hl = heartsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleLeft; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false;
            var mirror = heartsRow.gameObject.AddComponent<RtlLayoutMirror>();
            EU.Set(mirror, "mirrorAnchors", true);
            var hearts = new List<Object>();
            for (int i = 0; i < 3; i++)
                hearts.Add(NewImage("Heart" + (i + 1), heartsRow, EU.Sprite("UI/heart_full.png"), 0.5f, 0.5f, Vector2.zero, new Vector2(88, 88)));

            var pill = NewImage("StarCounter", hudRoot, EU.Sprite("UI/prompt_panel.png"), 0.5f, 1f, new Vector2(0, -66), new Vector2(380, 100), Color.white, true);
            var starIcon = NewImage("StarIcon", pill.transform, EU.Sprite("UI/star_icon.png"), 0f, 0.5f, new Vector2(58, 2), new Vector2(76, 76));
            var counter = NewText("Count", pill.transform, "0 / 12", 54, Color.white, TextAlignmentOptions.Center, 0.5f, 0.5f, new Vector2(8, 2), new Vector2(190, 80), OutlineMaterial, localized: false);
            var lockIcon = NewImage("PortalStatus", pill.transform, EU.Sprite("UI/Icons/icon_lock.png"), 1f, 0.5f, new Vector2(-52, 2), new Vector2(52, 52), Gold);
            NewText("Caption", hudRoot, "hud.starsPortal", 26, new Color(0.92f, 0.88f, 1f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -134), new Vector2(420, 36), OutlineMaterial);

            var scoreText = NewText("Score", hudRoot, "hud.score", 44, Gold, TextAlignmentOptions.Right, 1f, 1f, new Vector2(-375, -68), new Vector2(380, 70), OutlineMaterial);
            var scoreMirror = scoreText.gameObject.AddComponent<RtlLayoutMirror>();
            EU.Set(scoreMirror, "mirrorAnchors", true);
            EU.Set(scoreMirror, "reverseLayoutGroup", false);
            var pause = NewButton("PauseButton", hudRoot, "", ButtonStyle.Purple, 1f, 1f, new Vector2(-92, -68), new Vector2(110, 104), EU.Sprite("UI/Icons/icon_pause.png"));
            var pauseMirror = pause.gameObject.AddComponent<RtlLayoutMirror>();
            EU.Set(pauseMirror, "mirrorAnchors", true);
            EU.Set(pauseMirror, "reverseLayoutGroup", false);
            pause.navigation = new Navigation { mode = Navigation.Mode.None };

            var hud = hudRoot.gameObject.AddComponent<HUDController>();
            EU.SetArray(hud, "hearts", hearts);
            EU.Set(hud, "heartFull", EU.Sprite("UI/heart_full.png"));
            EU.Set(hud, "heartEmpty", EU.Sprite("UI/heart_empty.png"));
            EU.Set(hud, "starCounter", counter);
            EU.Set(hud, "starIcon", starIcon.rectTransform);
            EU.Set(hud, "portalStatusIcon", lockIcon);
            EU.Set(hud, "portalLockedSprite", EU.Sprite("UI/Icons/icon_lock.png"));
            EU.Set(hud, "portalUnlockedSprite", EU.Sprite("UI/Icons/icon_unlock.png"));
            EU.Set(hud, "scoreLabel", scoreText.GetComponent<LocalizedText>());
            EU.Set(hud, "pauseButton", pause);

            // Messages
            var toast = Toast(canvas.transform, "Toast", new Vector2(0, 250), new Vector2(980, 150), 44, Color.white, false);
            var banner = Toast(canvas.transform, "ZoneBanner", new Vector2(0, 330), new Vector2(820, 120), 54, Gold, true);

            // Pause
            var (pauseRoot, pauseBox) = NewPanel("PauseMenu", canvas.transform, new Vector2(760, 780), 0.6f);
            MenuScenesBuilder.Title(pauseBox, "pause.title", -85);
            var resume = NewButton("ResumeButton", pauseBox, "pause.resume", ButtonStyle.Yellow, 0.5f, 1f, new Vector2(0, -225), new Vector2(480, 108), EU.Sprite("UI/Icons/icon_play.png"));
            var restart = NewButton("RestartButton", pauseBox, "pause.restart", ButtonStyle.Purple, 0.5f, 1f, new Vector2(0, -355), new Vector2(480, 104), EU.Sprite("UI/Icons/icon_restart.png"));
            var settingsBtn = NewButton("SettingsButton", pauseBox, "menu.settings", ButtonStyle.Purple, 0.5f, 1f, new Vector2(0, -480), new Vector2(480, 104), EU.Sprite("UI/Icons/icon_gear.png"));
            var menuBtn = NewButton("MainMenuButton", pauseBox, "pause.mainmenu", ButtonStyle.Purple, 0.5f, 1f, new Vector2(0, -605), new Vector2(480, 104), EU.Sprite("UI/Icons/icon_home.png"));
            var pauseMenu = pauseRoot.gameObject.AddComponent<PauseMenuController>();
            EU.Set(pauseMenu, "firstSelected", resume);
            EU.Set(pauseMenu, "content", pauseBox);
            EU.Set(pauseMenu, "resumeButton", resume);
            EU.Set(pauseMenu, "restartButton", restart);
            EU.Set(pauseMenu, "settingsButton", settingsBtn);
            EU.Set(pauseMenu, "mainMenuButton", menuBtn);

            var settings = MenuScenesBuilder.BuildSettingsPanel(canvas.transform);

            // Game Over
            var (goRoot, goBox) = NewPanel("GameOver", canvas.transform, new Vector2(980, 920), 0.72f);
            var goTitle = MenuScenesBuilder.Title(goBox, "gameover.title", -95, 100);
            goTitle.colorGradient = new VertexGradient(new Color(1f, 0.95f, 1f), new Color(1f, 0.95f, 1f), new Color(1f, 0.6f, 0.75f), new Color(1f, 0.6f, 0.75f));
            var heart = NewImage("BrokenHeart", goBox, EU.Sprite("UI/heart_broken.png"), 0.5f, 1f, new Vector2(0, -280), new Vector2(210, 210));
            var goMsg = NewText("Message", goBox, "gameover.hearts", 40, TextLight, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -425), new Vector2(860, 64), OutlineMaterial);
            var cpBtn = NewButton("CheckpointButton", goBox, "gameover.checkpoint", ButtonStyle.Yellow, 0.5f, 1f, new Vector2(0, -545), new Vector2(640, 106), EU.Sprite("UI/Icons/icon_restart.png"), 40);
            var rlBtn = NewButton("RestartButton", goBox, "gameover.restart", ButtonStyle.Purple, 0.5f, 1f, new Vector2(0, -670), new Vector2(560, 102), EU.Sprite("UI/Icons/icon_restart.png"));
            var goMenu = NewButton("MainMenuButton", goBox, "gameover.mainmenu", ButtonStyle.Purple, 0.5f, 1f, new Vector2(0, -790), new Vector2(560, 102), EU.Sprite("UI/Icons/icon_home.png"));
            var gameOver = goRoot.gameObject.AddComponent<GameOverController>();
            EU.Set(gameOver, "firstSelected", cpBtn);
            EU.Set(gameOver, "content", goBox);
            EU.Set(gameOver, "messageLabel", goMsg.GetComponent<LocalizedText>());
            EU.Set(gameOver, "checkpointButton", cpBtn);
            EU.Set(gameOver, "restartButton", rlBtn);
            EU.Set(gameOver, "mainMenuButton", goMenu);
            EU.Set(gameOver, "brokenHeart", heart.rectTransform);

            // Victory
            var (vRoot, vBox) = NewPanel("Victory", canvas.transform, new Vector2(1040, 960), 0.6f);
            var confettiRt = NewRect("Confetti", vRoot, 0.5f, 0.5f, new Vector2(0, 120), new Vector2(10, 10));
            var confetti = confettiRt.gameObject.AddComponent<UIConfetti>();
            EU.SetArray(confetti, "sprites", new List<Object> { EU.Sprite("UI/star_icon.png"), EU.Sprite("VFX/sparkle.png"), EU.Sprite("Collectibles/star_golden.png") });
            var vGlow = NewImage("Glow", vBox, EU.Sprite("VFX/glow.png"), 0.5f, 1f, new Vector2(0, 20), new Vector2(560, 560), new Color(1f, 0.85f, 0.4f, 0.55f));
            vGlow.gameObject.AddComponent<PulseGlow>();
            var bigStar = NewImage("BigStar", vBox, EU.Sprite("UI/star_big.png"), 0.5f, 1f, new Vector2(0, 20), new Vector2(230, 230));
            MenuScenesBuilder.Title(vBox, "victory.title", -175, 110);
            var ribbon = NewImage("Ribbon", vBox, EU.Sprite("UI/ribbon.png"), 0.5f, 1f, new Vector2(0, -330), new Vector2(860, 186));
            NewText("Banner", ribbon.transform, "victory.banner", 50, TextBrown, TextAlignmentOptions.Center, 0.5f, 0.5f, new Vector2(0, 26), new Vector2(560, 80), DarkTextMaterial, title: true);
            var stars = NewText("Stars", vBox, "victory.stars", 42, Color.white, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -470), new Vector2(800, 56), OutlineMaterial);
            var golden = NewText("Golden", vBox, "victory.golden", 36, new Color(1f, 0.8f, 0.45f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -527), new Vector2(800, 50), OutlineMaterial);
            var vScore = NewText("Score", vBox, "victory.score", 54, Gold, TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -600), new Vector2(800, 72), OutlineMaterial);
            var best = NewText("Best", vBox, "victory.best", 34, new Color(0.88f, 0.84f, 1f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -664), new Vector2(800, 48), OutlineMaterial);
            var record = NewText("NewRecord", vBox, "victory.record", 36, new Color(1f, 0.55f, 0.75f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(330, -585), new Vector2(300, 60), OutlineMaterial);
            record.rectTransform.localRotation = Quaternion.Euler(0, 0, 12f);
            record.gameObject.AddComponent<PulseGlow>();
            NewText("Thanks", vBox, "victory.thanks", 30, new Color(0.85f, 0.95f, 1f), TextAlignmentOptions.Center, 0.5f, 1f, new Vector2(0, -725), new Vector2(880, 46), OutlineMaterial);
            var again = NewButton("PlayAgainButton", vBox, "victory.playagain", ButtonStyle.Yellow, 0.5f, 0f, new Vector2(-220, 95), new Vector2(400, 106), EU.Sprite("UI/Icons/icon_restart.png"));
            var vMenu = NewButton("MainMenuButton", vBox, "victory.mainmenu", ButtonStyle.Purple, 0.5f, 0f, new Vector2(220, 95), new Vector2(400, 106), EU.Sprite("UI/Icons/icon_home.png"));
            vBox.gameObject.AddComponent<HorizontalMirrorPair>().Configure(again.GetComponent<RectTransform>(), vMenu.GetComponent<RectTransform>());
            var victory = vRoot.gameObject.AddComponent<VictoryController>();
            EU.Set(victory, "firstSelected", again);
            EU.Set(victory, "content", vBox);
            EU.Set(victory, "starsLabel", stars.GetComponent<LocalizedText>());
            EU.Set(victory, "goldenLabel", golden.GetComponent<LocalizedText>());
            EU.Set(victory, "scoreLabel", vScore.GetComponent<LocalizedText>());
            EU.Set(victory, "bestLabel", best.GetComponent<LocalizedText>());
            EU.Set(victory, "newRecordBadge", record.gameObject);
            EU.Set(victory, "confetti", confetti);
            EU.Set(victory, "bigStar", bigStar.rectTransform);
            EU.Set(victory, "playAgainButton", again);
            EU.Set(victory, "mainMenuButton", vMenu);

            var confirm = MenuScenesBuilder.BuildConfirmDialog(canvas.transform);

            EU.Set(ui, "context", context);
            EU.Set(ui, "hud", hud);
            EU.Set(ui, "pauseMenu", pauseMenu);
            EU.Set(ui, "settings", settings);
            EU.Set(ui, "gameOver", gameOver);
            EU.Set(ui, "victory", victory);
            EU.Set(ui, "confirmDialog", confirm);
            EU.Set(ui, "toast", toast);
            EU.Set(ui, "zoneBanner", banner);
            EU.Set(ui, "hudGroup", hudGroup);
        }

        private static MessageToast Toast(Transform canvas, string name, Vector2 pos, Vector2 size, float fontSize, Color color, bool title)
        {
            var root = NewRect(name, canvas, 0.5f, 0.5f, pos, size);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var box = NewImage("Box", root, EU.Sprite("UI/prompt_panel.png"), 0.5f, 0.5f, Vector2.zero, size, Color.white, true);
            var label = NewText("Text", box.transform, "", fontSize, color, TextAlignmentOptions.Center, 0.5f, 0.5f, Vector2.zero, size - new Vector2(60, 24), OutlineMaterial, title, localized: false);
            var toast = root.gameObject.AddComponent<MessageToast>();
            EU.Set(toast, "group", group);
            EU.Set(toast, "box", box.rectTransform);
            EU.Set(toast, "label", label);
            return toast;
        }
    }
}
