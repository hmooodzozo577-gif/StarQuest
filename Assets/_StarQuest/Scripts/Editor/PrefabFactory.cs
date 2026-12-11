using System.Collections.Generic;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Enemies;
using StarQuest.Gameplay;
using StarQuest.Localization;
using StarQuest.Player;
using StarQuest.SaveSystem;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace StarQuest.EditorTools
{
    /// <summary>Creates every reusable prefab of the game.</summary>
    public static class PrefabFactory
    {
        public class Refs
        {
            public GameConfig gameConfig;
            public PlayerMovementConfig movement;
            public AudioLibrary audioLibrary;
            public Material additive;      // glow sprites
            public Material sparkleAdd;    // sparkle particles
            public Material dotAdd;        // soft dot particles
            public Material dustAlpha;     // dust particles
            public AnimatorController playerAnimator;
            public AnimatorController blobAnimator;
            public AnimatorController mushroomAnimator;
        }

        public static Refs R;

        public const string P = EU.Prefabs;

        // ------------------------------------------------------------------ helpers

        public static GameObject Save(GameObject go, string path)
        {
            EU.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static SpriteRenderer NewSprite(string name, Transform parent, Sprite sprite, int order, Vector3 localPos = default, float scale = 1f)
        {
            var go = EU.Go(name, parent, localPos);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        public static SpriteRenderer Glow(Transform parent, Color color, float size, int order, Vector3 localPos = default)
        {
            var sr = NewSprite("Glow", parent, EU.Sprite("VFX/glow.png"), order, localPos, size / 2f);
            sr.sharedMaterial = R.additive;
            sr.color = color;
            return sr;
        }

        public struct PS
        {
            public int burst;
            public float rate;
            public Vector2 lifetime, speed, size;
            public Color colorA, colorB;
            public float gravity;
            public float radius;
            public Vector3 box;
            public bool loop;
            public bool worldSpace;
            public int max;
            public float duration;
            public bool fadeOut;
            public bool shrink;
            public float spin;
            public Vector3 velocity;
        }

        public static ParticleSystem Particles(string name, Transform parent, Material mat, PS c, int order, Vector3 localPos = default)
        {
            var go = EU.Go(name, parent, localPos);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = c.duration > 0 ? c.duration : 1f;
            main.loop = c.loop;
            main.playOnAwake = c.loop;
            main.startLifetime = new ParticleSystem.MinMaxCurve(c.lifetime.x, c.lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(c.speed.x, c.speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(c.size.x, c.size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(c.colorA, c.colorB);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = c.gravity;
            main.simulationSpace = c.worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = c.max > 0 ? c.max : 200;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var em = ps.emission;
            em.rateOverTime = c.rate;
            if (c.burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)c.burst) });

            var shape = ps.shape;
            if (c.box != Vector3.zero)
            {
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = c.box;
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = Mathf.Max(0.01f, c.radius);
            }

            if (c.velocity != Vector3.zero)
            {
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.x = new ParticleSystem.MinMaxCurve(c.velocity.x * 0.6f, c.velocity.x);
                vel.y = new ParticleSystem.MinMaxCurve(c.velocity.y * 0.6f, c.velocity.y);
                vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            }

            if (c.fadeOut)
            {
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(g);
            }
            if (c.shrink)
            {
                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1f), new Keyframe(1, 0.1f)));
            }
            if (c.spin != 0f)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-c.spin * Mathf.Deg2Rad, c.spin * Mathf.Deg2Rad);
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = order;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        // ------------------------------------------------------------------ effects

        public static GameObject StarBurstEffect(bool golden)
        {
            var root = EU.Go(golden ? "GoldenStarBurst" : "StarBurst");
            var c = golden ? new Color(1f, 0.75f, 0.25f) : new Color(1f, 0.95f, 0.55f);
            Particles("Sparkles", root.transform, R.sparkleAdd, new PS
            {
                burst = golden ? 30 : 14, lifetime = new Vector2(0.35f, 0.75f), speed = new Vector2(2f, golden ? 6f : 4.5f),
                size = new Vector2(0.18f, golden ? 0.55f : 0.4f), colorA = c, colorB = Color.white, gravity = 0.3f, radius = 0.1f,
                fadeOut = true, shrink = true, spin = 180f, duration = 1f, worldSpace = true
            }, 60).Play();
            Particles("Ring", root.transform, R.dotAdd, new PS
            {
                burst = golden ? 24 : 12, lifetime = new Vector2(0.3f, 0.45f), speed = new Vector2(golden ? 5f : 3.5f, golden ? 6f : 4f),
                size = new Vector2(0.12f, 0.2f), colorA = c, colorB = c, radius = 0.05f, fadeOut = true, duration = 1f, worldSpace = true
            }, 60);
            var glow = Glow(root.transform, new Color(c.r, c.g, c.b, 0.9f), golden ? 3f : 2f, 59);
            glow.gameObject.AddComponent<FadeAndScaleOut>();
            root.AddComponent<AutoDestroy>();
            EU.Set(root.GetComponent<AutoDestroy>(), "lifetime", 1.2f);
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
            {
                var m = ps.main;
                m.playOnAwake = true;
            }
            return Save(root, P + "/Collectibles/" + root.name + ".prefab");
        }

        public static GameObject ScorePopupPrefab()
        {
            var root = EU.Go("ScorePopup");
            var textGo = EU.Go("Text", root.transform);
            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.font = UIFactory.BodyFont;
            tmp.fontSharedMaterial = UIFactory.OutlineMaterial;
            tmp.fontSize = 5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = "+1";
            tmp.sortingOrder = 70;
            tmp.rectTransform.sizeDelta = new Vector2(3f, 1.2f);
            var popup = root.AddComponent<ScorePopup>();
            EU.Set(popup, "label", tmp);
            return Save(root, P + "/UI/ScorePopup.prefab");
        }

        // ------------------------------------------------------------------ player

        public static GameObject Player()
        {
            var root = EU.Go("Player");
            root.layer = EU.Layer("Player");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = R.movement.gravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            var col = root.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.62f, 1.22f);
            col.offset = new Vector2(0f, 0.62f);
            var mat = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            mat = EU.CreateOrReplace(mat, EU.Materials + "/PlayerNoFriction.physicsMaterial2D");
            col.sharedMaterial = mat;

            var visual = EU.Go("Visual", root.transform);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = EU.Sprite("Characters/Player/player_idle_0.png");
            sr.sortingOrder = 30;
            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = R.playerAnimator;

            var dust = Particles("LandingDust", root.transform, R.dustAlpha, new PS
            {
                burst = 8, lifetime = new Vector2(0.3f, 0.5f), speed = new Vector2(0.6f, 1.6f), size = new Vector2(0.25f, 0.45f),
                colorA = new Color(1f, 1f, 1f, 0.75f), colorB = new Color(0.85f, 0.8f, 1f, 0.6f), box = new Vector3(0.6f, 0.05f, 0f),
                fadeOut = true, shrink = false, duration = 0.5f, worldSpace = true, velocity = new Vector3(0f, 0.6f, 0f)
            }, 29, new Vector3(0f, 0.05f, 0f));
            var jumpDust = Particles("JumpDust", root.transform, R.dustAlpha, new PS
            {
                burst = 5, lifetime = new Vector2(0.25f, 0.4f), speed = new Vector2(0.4f, 1f), size = new Vector2(0.2f, 0.35f),
                colorA = new Color(1f, 1f, 1f, 0.6f), colorB = new Color(0.85f, 0.8f, 1f, 0.5f), box = new Vector3(0.4f, 0.05f, 0f),
                fadeOut = true, duration = 0.4f, worldSpace = true
            }, 29, new Vector3(0f, 0.05f, 0f));

            var controller = root.AddComponent<PlayerController>();
            EU.Set(controller, "config", R.movement);
            EU.Set(controller, "groundMask", (LayerMask)(1 << EU.Layer("Ground")));
            EU.Set(controller, "bodyCollider", col);
            EU.Set(controller, "visualRoot", visual.transform);

            var health = root.AddComponent<PlayerHealth>();
            EU.Set(health, "config", R.gameConfig);
            EU.Set(health, "controller", controller);
            EU.SetArray(health, "flashRenderers", new List<Object> { sr });

            var anim = root.AddComponent<PlayerAnimationController>();
            EU.Set(anim, "animator", animator);
            EU.Set(anim, "controller", controller);
            EU.Set(anim, "health", health);

            var feedback = root.AddComponent<PlayerFeedback>();
            EU.Set(feedback, "controller", controller);
            EU.Set(feedback, "health", health);
            EU.Set(feedback, "landingDust", dust);
            EU.Set(feedback, "jumpDust", jumpDust);

            return Save(root, P + "/Player/Player.prefab");
        }

        // ------------------------------------------------------------------ enemies

        public static GameObject Enemy(string name, Sprite sprite, AnimatorController animator, bool mushroom)
        {
            var root = EU.Go(name);
            root.layer = EU.Layer("Enemy");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (mushroom)
            {
                var c = root.AddComponent<CapsuleCollider2D>();
                c.isTrigger = true;
                c.size = new Vector2(0.72f, 0.95f);
                c.offset = new Vector2(0f, 0.5f);
            }
            else
            {
                var c = root.AddComponent<CircleCollider2D>();
                c.isTrigger = true;
                c.radius = 0.36f;
                c.offset = new Vector2(0f, 0.36f);
            }
            var visual = EU.Go("Visual", root.transform);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 25;
            visual.AddComponent<Animator>().runtimeAnimatorController = animator;

            var patrol = root.AddComponent<EnemyPatrol>();
            EU.Set(patrol, "mode", (int)(mushroom ? PatrolMode.PlatformEdges : PatrolMode.BetweenPoints));
            EU.Set(patrol, "groundMask", (LayerMask)(1 << EU.Layer("Ground")));
            EU.Set(patrol, "halfWidth", mushroom ? 0.36f : 0.4f);
            EU.Set(patrol, "visual", visual.transform);
            EU.Set(patrol, "speed", mushroom ? 1.1f : 1.8f);
            root.AddComponent<EnemyDamage>();
            return Save(root, P + "/Enemies/" + name + ".prefab");
        }

        // ------------------------------------------------------------------ collectibles

        public static GameObject Star(bool golden, GameObject burst)
        {
            var root = EU.Go(golden ? "GoldenStar" : "Star");
            root.layer = EU.Layer("Collectible");
            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = golden ? 0.48f : 0.4f;
            var visual = EU.Go("Visual", root.transform);
            var glowColor = golden ? new Color(1f, 0.62f, 0.15f, 0.85f) : new Color(1f, 0.9f, 0.45f, 0.6f);
            var glow = Glow(visual.transform, glowColor, golden ? 2.6f : 1.7f, 9);
            glow.gameObject.AddComponent<PulseGlow>();
            if (golden)
            {
                var ring = NewSprite("Rays", visual.transform, EU.Sprite("VFX/sparkle.png"), 9, Vector3.zero, 3.2f);
                ring.sharedMaterial = R.additive;
                ring.color = new Color(1f, 0.8f, 0.35f, 0.7f);
                ring.gameObject.AddComponent<Spinner>();
                EU.Set(ring.GetComponent<Spinner>(), "degreesPerSecond", 40f);
                Particles("Twinkle", visual.transform, R.sparkleAdd, new PS
                {
                    rate = 4f, lifetime = new Vector2(0.6f, 1f), speed = new Vector2(0.1f, 0.4f), size = new Vector2(0.15f, 0.3f),
                    colorA = new Color(1f, 0.85f, 0.4f), colorB = Color.white, radius = 0.5f, loop = true, fadeOut = true, duration = 1f
                }, 11);
            }
            NewSprite("Star", visual.transform, EU.Sprite(golden ? "Collectibles/star_golden.png" : "Collectibles/star.png"), 10);
            var star = root.AddComponent<StarCollectible>();
            EU.Set(star, "starType", (int)(golden ? StarType.Golden : StarType.Ordinary));
            EU.Set(star, "visual", visual.transform);
            EU.Set(star, "collectEffectPrefab", burst);
            return Save(root, P + "/Collectibles/" + root.name + ".prefab");
        }

        // ------------------------------------------------------------------ hazards & platforms

        public static GameObject Spikes()
        {
            var root = EU.Go("Spikes");
            root.layer = EU.Layer("Hazard");
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = EU.Sprite("Obstacles/spikes.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(1f, 0.5f);
            sr.sortingOrder = 5;
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 0.3f);
            col.offset = new Vector2(0f, 0.17f);
            root.AddComponent<Hazard>();
            return Save(root, P + "/Environment/Spikes.prefab");
        }

        public static GameObject SpikeBall()
        {
            var root = EU.Go("SpikeBall");
            root.layer = EU.Layer("Hazard");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;
            var visual = EU.Go("Visual", root.transform);
            Glow(visual.transform, new Color(1f, 0.35f, 0.85f, 0.6f), 2.2f, 19);
            NewSprite("Ball", visual.transform, EU.Sprite("Obstacles/spike_ball.png"), 20);
            var spin = visual.AddComponent<Spinner>();
            EU.Set(spin, "degreesPerSecond", -140f);
            root.AddComponent<PathMover>();
            root.AddComponent<Hazard>();
            return Save(root, P + "/Environment/SpikeBall.prefab");
        }

        public static GameObject Platform(string theme)
        {
            var root = EU.Go("MovingPlatform_" + theme);
            root.layer = EU.Layer("Ground");
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.9f, 0.42f);
            col.offset = new Vector2(0f, 0.04f);
            var sr = NewSprite("Visual", root.transform, EU.Sprite("Environment/Platforms/platform_" + theme + ".png"), 1);
            if (theme != "meadow") Glow(root.transform, theme == "cave" ? new Color(0.45f, 0.95f, 1f, 0.35f) : new Color(1f, 0.85f, 0.4f, 0.3f), 3.2f, 0, new Vector3(0, -0.2f, 0));
            root.AddComponent<MovingPlatform>();
            return Save(root, P + "/Environment/" + root.name + ".prefab");
        }

        // ------------------------------------------------------------------ checkpoint & portal

        public static GameObject Checkpoint()
        {
            var root = EU.Go("Checkpoint");
            root.layer = EU.Layer("Trigger");
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.3f, 2.4f);
            col.offset = new Vector2(0f, 1.2f);
            var off = EU.Go("Inactive", root.transform);
            NewSprite("Lantern", off.transform, EU.Sprite("Environment/Props/checkpoint_off.png"), -5);
            var on = EU.Go("Active", root.transform);
            var g = Glow(on.transform, new Color(1f, 0.82f, 0.35f, 0.8f), 3.2f, -6, new Vector3(0f, 1.45f, 0f));
            g.gameObject.AddComponent<PulseGlow>();
            NewSprite("Lantern", on.transform, EU.Sprite("Environment/Props/checkpoint_on.png"), -5);
            var burst = Particles("ActivationBurst", root.transform, R.sparkleAdd, new PS
            {
                burst = 36, lifetime = new Vector2(0.6f, 1.1f), speed = new Vector2(2f, 5.5f), size = new Vector2(0.2f, 0.5f),
                colorA = new Color(1f, 0.85f, 0.35f), colorB = Color.white, radius = 0.3f, fadeOut = true, shrink = true, spin = 200f,
                gravity = 0.4f, duration = 1f, worldSpace = true
            }, 40, new Vector3(0f, 1.45f, 0f));
            var loop = Particles("ActiveLoop", on.transform, R.dotAdd, new PS
            {
                rate = 6f, lifetime = new Vector2(1f, 1.8f), speed = new Vector2(0.1f, 0.3f), size = new Vector2(0.08f, 0.16f),
                colorA = new Color(1f, 0.9f, 0.5f), colorB = Color.white, radius = 0.35f, loop = true, fadeOut = true,
                duration = 2f, velocity = new Vector3(0f, 0.8f, 0f), worldSpace = true
            }, 40, new Vector3(0f, 1.4f, 0f));
            var respawn = EU.Go("RespawnPoint", root.transform, new Vector3(0.9f, 0.05f, 0f));
            var cp = root.AddComponent<Gameplay.Checkpoint>();
            EU.Set(cp, "checkpointId", "checkpoint_caverns");
            EU.Set(cp, "respawnPoint", respawn.transform);
            EU.Set(cp, "inactiveVisual", off);
            EU.Set(cp, "activeVisual", on);
            EU.Set(cp, "activationBurst", burst);
            EU.Set(cp, "activeLoop", loop);
            on.SetActive(false);
            return Save(root, P + "/Environment/Checkpoint.prefab");
        }

        public static TextMeshPro WorldText(string name, Transform parent, string keyOrText, float fontSize, Vector2 size, Color color, int order, bool localized, Vector3 pos)
        {
            var go = EU.Go(name, parent, pos);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = UIFactory.BodyFont;
            tmp.fontSharedMaterial = UIFactory.OutlineMaterial;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = fontSize * 0.4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.color = color;
            tmp.sortingOrder = order;
            tmp.rectTransform.sizeDelta = size;
            tmp.text = keyOrText;
            if (localized)
            {
                var lt = go.AddComponent<LocalizedText>();
                EU.Set(lt, "key", keyOrText);
            }
            return tmp;
        }

        public static GameObject Portal()
        {
            var root = EU.Go("CelestialPortal");
            root.layer = EU.Layer("Trigger");
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.4f, 3.2f);
            col.offset = new Vector2(0f, 1.6f);

            NewSprite("Arch", root.transform, EU.Sprite("Portal/portal_arch.png"), -4);
            var locked = EU.Go("Locked", root.transform);
            // The oval shape comes from the parent's scale; the child spins so the swirl turns inside the oval.
            var lockedOval = EU.Go("VortexOval", locked.transform, new Vector3(0f, 1.62f, 0f));
            lockedOval.transform.localScale = new Vector3(0.82f, 1.18f, 1f);
            var lv = NewSprite("Vortex", lockedOval.transform, EU.Sprite("Portal/vortex_locked.png"), -5);
            var ls = lv.gameObject.AddComponent<Spinner>();
            EU.Set(ls, "degreesPerSecond", 25f);
            var lockIcon = NewSprite("Padlock", locked.transform, EU.Sprite("Portal/padlock.png"), -3, new Vector3(0f, 1.55f, 0f), 0.9f);
            lockIcon.gameObject.AddComponent<Bobbing>();

            var unlocked = EU.Go("Unlocked", root.transform);
            var ug = Glow(unlocked.transform, new Color(0.55f, 0.95f, 1f, 0.9f), 6f, -7, new Vector3(0f, 1.7f, 0f));
            ug.gameObject.AddComponent<PulseGlow>();
            var unlockedOval = EU.Go("VortexOval", unlocked.transform, new Vector3(0f, 1.62f, 0f));
            unlockedOval.transform.localScale = new Vector3(0.82f, 1.18f, 1f);
            var uv = NewSprite("Vortex", unlockedOval.transform, EU.Sprite("Portal/vortex_unlocked.png"), -5);
            var us = uv.gameObject.AddComponent<Spinner>();
            EU.Set(us, "degreesPerSecond", -120f);
            var loop = Particles("Swirl", unlocked.transform, R.sparkleAdd, new PS
            {
                rate = 14f, lifetime = new Vector2(0.8f, 1.4f), speed = new Vector2(0.2f, 0.6f), size = new Vector2(0.12f, 0.3f),
                colorA = new Color(0.6f, 0.95f, 1f), colorB = Color.white, box = new Vector3(1.6f, 2.4f, 0f), loop = true,
                fadeOut = true, duration = 2f, velocity = new Vector3(0f, 0.5f, 0f), spin = 120f
            }, -2, new Vector3(0f, 1.7f, 0f));
            var burst = Particles("UnlockBurst", root.transform, R.sparkleAdd, new PS
            {
                burst = 60, lifetime = new Vector2(0.8f, 1.5f), speed = new Vector2(3f, 8f), size = new Vector2(0.25f, 0.6f),
                colorA = new Color(0.6f, 0.95f, 1f), colorB = new Color(1f, 0.9f, 0.5f), radius = 0.8f, fadeOut = true, shrink = true,
                spin = 200f, gravity = 0.2f, duration = 1.5f, worldSpace = true
            }, 45, new Vector3(0f, 1.7f, 0f));

            // requirement plaque
            var plaque = NewSprite("RequirementPlaque", root.transform, EU.Sprite("Portal/plaque.png"), -3, new Vector3(-2.9f, 0.55f, 0f), 1.1f);
            var label = WorldText("Count", plaque.transform, "0 / 12", 3.6f, new Vector2(1.05f, 0.42f), new Color(1f, 0.92f, 0.6f), -2, false, new Vector3(0.2f, 0.02f, 0f));
            var post = NewSprite("Post", root.transform, EU.Sprite("Environment/Props/lantern_post.png"), -4, new Vector3(-2.9f, 0f, 0f), 0.6f);
            post.enabled = false;

            // interact prompt
            var prompt = EU.Go("InteractPrompt", root.transform, new Vector3(0f, 3.75f, 0f));
            var bg = prompt.AddComponent<SpriteRenderer>();
            bg.sprite = EU.Sprite("UI/prompt_panel.png");
            bg.drawMode = SpriteDrawMode.Sliced;
            bg.size = new Vector2(3.6f, 0.9f);
            bg.sortingOrder = 60;
            WorldText("Text", prompt.transform, "portal.enter", 3.2f, new Vector2(3.3f, 0.75f), Color.white, 61, true, Vector3.zero);
            prompt.AddComponent<Bobbing>();

            var entry = EU.Go("EntryPoint", root.transform, new Vector3(0f, 1.4f, 0f));
            var portal = root.AddComponent<PortalController>();
            EU.Set(portal, "config", R.gameConfig);
            EU.Set(portal, "lockedVisual", locked);
            EU.Set(portal, "unlockedVisual", unlocked);
            EU.Set(portal, "unlockBurst", burst);
            EU.Set(portal, "unlockedLoop", loop);
            EU.Set(portal, "requirementLabel", label);
            EU.Set(portal, "interactPrompt", prompt);
            EU.Set(portal, "entryPoint", entry.transform);
            unlocked.SetActive(false);
            prompt.SetActive(false);
            return Save(root, P + "/Environment/CelestialPortal.prefab");
        }

        public static GameObject TutorialPromptPrefab()
        {
            var root = EU.Go("TutorialPrompt");
            var bg = root.AddComponent<SpriteRenderer>();
            bg.sprite = EU.Sprite("UI/prompt_panel.png");
            bg.drawMode = SpriteDrawMode.Sliced;
            bg.size = new Vector2(5.8f, 1.15f);
            bg.sortingOrder = 55;
            var text = WorldText("Text", root.transform, "tutorial.move", 3.4f, new Vector2(5.4f, 0.95f), Color.white, 56, true, Vector3.zero);
            var prompt = root.AddComponent<TutorialPrompt>();
            EU.Set(prompt, "background", bg);
            EU.Set(prompt, "label", text);
            EU.Set(prompt, "showDistance", 3.4f);
            return Save(root, P + "/UI/TutorialPrompt.prefab");
        }

        // ------------------------------------------------------------------ services

        public static GameObject Services()
        {
            var root = EU.Go("StarQuestServices");
            var servicesRoot = root.AddComponent<ServicesRoot>();
            var settings = EU.Go("Settings", root.transform).AddComponent<SettingsManager>();
            var loc = EU.Go("Localization", root.transform).AddComponent<LocalizationManager>();
            EU.Set(loc, "stringTable", EU.Load<TextAsset>(EU.Root + "/Localization/Resources/StarQuestStrings.txt"));
            EU.Set(loc, "primaryFont", UIFactory.BodyFont);
            var audio = EU.Go("Audio", root.transform).AddComponent<AudioManager>();
            EU.Set(audio, "library", R.audioLibrary);

            var loaderGo = EU.Go("SceneLoader", root.transform);
            var loader = loaderGo.AddComponent<SceneLoader>();
            var canvas = UIFactory.NewCanvas("FadeCanvas", 1000);
            canvas.transform.SetParent(loaderGo.transform, false);
            Object.DestroyImmediate(canvas.GetComponent<GraphicRaycaster>());
            var fade = UIFactory.NewFullImage("Fade", canvas.transform, null, new Color(0.04f, 0.02f, 0.1f, 1f), true);
            var group = fade.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            EU.Set(loader, "fadeOverlay", group);

            EU.Set(servicesRoot, "settings", settings);
            EU.Set(servicesRoot, "localization", loc);
            EU.Set(servicesRoot, "audioManager", audio);
            EU.Set(servicesRoot, "sceneLoader", loader);
            return Save(root, EU.Root + "/Resources/StarQuestServices.prefab");
        }
    }
}
