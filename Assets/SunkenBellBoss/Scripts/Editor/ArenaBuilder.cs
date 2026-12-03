using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AO.SunkenBell.EditorTools
{
    /// <summary>
    /// Tools > Sunken Bell > Build Boss Scene
    ///
    /// Makes Assets/SunkenBellBoss/Scenes/WardenArena.unity from a COPY of the course template scene
    /// (Assets/Brolive/Scene/Brolive Boss.unity), so it keeps the course's Game Manager, Player, camera,
    /// screen fader, music and health-bar UI. Then it swaps the example boss and ground for:
    ///
    /// LEVEL: "The Sunken Nave" - a round, flooded cathedral 40 m across.
    ///   - Open centre + low DAIS: where the Warden lands Requiem Toll. Kept clear so the player always has room to dodge.
    ///   - 4 BELL PILLARS on the diagonals (+-8, +-8): stun the boss with Bell Charge, hide behind them from Requiem Toll.
    ///   - Ruined PEWS in the east and west aisles: low cover that blocks Chime Bolts and can be jumped.
    ///   - ALTAR + giant cracked bell at the north: the Warden's throne, where it starts the fight.
    ///   - Player enters from the south, facing the boss across the whole arena.
    ///   - Stained-glass windows, candles around the dais, moonlight and fog for mood.
    ///
    /// No course script is modified: the Warden uses the course Damageable (hooked to the boss health bar),
    /// hurts the course player through its Damageable, and calls GameManager.GoToNextLevel on death.
    /// </summary>
    public static class ArenaBuilder
    {
        const string Root = "Assets/SunkenBellBoss";
        const string MatFolder = Root + "/Materials";
        const string SceneFolder = Root + "/Scenes";
        const string ScenePath = SceneFolder + "/WardenArena.unity";
        const string TemplateScene = "Assets/Brolive/Scene/Brolive Boss.unity";

        const float ArenaRadius = 21f;   // inner face of the wall
        const float WallHeight = 5f;     // low enough that the course's high-angle camera sees over it

        const int BossMaxHealth = 30;    // player sword does 2 per hit (about 15 hits)
        const string BossTitle = "The Warden of the Sunken Bell";

        static readonly Color FogColor = new Color(0.06f, 0.07f, 0.11f);

        [MenuItem("Tools/Sunken Bell/Build Boss Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(TemplateScene))
            {
                EditorUtility.DisplayDialog("Sunken Bell", "Couldn't find the course template scene:\n" + TemplateScene, "OK");
                return;
            }

            Directory.CreateDirectory(MatFolder);
            Directory.CreateDirectory(SceneFolder);
            AssetDatabase.Refresh();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (!EditorUtility.DisplayDialog("Sunken Bell",
                        "Rebuild WardenArena.unity from the course template?\nAny manual changes to that scene will be replaced.",
                        "Rebuild", "Cancel"))
                    return;
                AssetDatabase.DeleteAsset(ScenePath);
            }

            AssetDatabase.CopyAsset(TemplateScene, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // ---------- remove the template's example boss and its ground ----------
            RemoveByName("Enemy Test");
            RemoveByName("Ground");
            RemoveByName("NavMesh Surface");
            // The template's crates would sit inside the cathedral; the Death Zone kill-plane below the level stays.
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t && t.name.StartsWith("Crate")) Object.DestroyImmediate(t.gameObject);

            // ---------- materials ----------
            var m = new Mats
            {
                floor = Mat("Floor", new Color(0.2f, 0.22f, 0.24f), smooth: 0.3f),
                inlay = Mat("FloorInlay", new Color(0.55f, 0.45f, 0.2f), smooth: 0.6f, metal: 0.8f),
                water = Mat("Water", new Color(0.12f, 0.3f, 0.38f, 0.45f), smooth: 0.95f, transparent: true),
                wall = Mat("Wall", new Color(0.16f, 0.17f, 0.21f)),
                buttress = Mat("Buttress", new Color(0.24f, 0.25f, 0.28f)),
                window = Mat("StainedGlass", new Color(0.25f, 0.35f, 0.9f), emission: 2.2f),
                windowWarm = Mat("StainedGlassWarm", new Color(0.8f, 0.3f, 0.5f), emission: 2f),
                pillar = Mat("Pillar", new Color(0.62f, 0.6f, 0.55f)),
                bronze = Mat("Bronze", new Color(0.55f, 0.4f, 0.18f), smooth: 0.55f, metal: 0.9f),
                wood = Mat("PewWood", new Color(0.28f, 0.17f, 0.1f)),
                rubble = Mat("Rubble", new Color(0.38f, 0.37f, 0.35f)),
                wax = Mat("CandleWax", new Color(0.9f, 0.86f, 0.75f)),
                flame = Mat("CandleFlame", new Color(1f, 0.6f, 0.2f), emission: 4f),
                altar = Mat("Altar", new Color(0.3f, 0.29f, 0.3f)),
            };

            // ---------- level (on the course's Environment layer so the player stands on it) ----------
            var level = new GameObject("SunkenNave").transform;
            var envGroup = GameObject.Find("- Environment -");
            if (envGroup) level.SetParent(envGroup.transform, true);

            var center = new GameObject("ArenaCenter").transform;
            center.SetParent(level);

            BuildFloor(level, m);
            BuildWalls(level, m);
            BuildDais(level, m);
            BuildPillars(level, m);
            BuildPews(level, m);
            BuildAltar(level, m);
            BuildRubble(level, m);
            var light = BuildLighting(level, m);
            SetLayerRecursive(level.gameObject, LayerMask.NameToLayer("Environment"));

            // ---------- the Warden (starts in front of the altar) ----------
            var wardenMats = new WardenMats
            {
                armor = Mat("WardenArmor", new Color(0.2f, 0.22f, 0.26f), smooth: 0.5f, metal: 0.6f),
                trim = m.bronze,
                bell = Mat("WardenBell", new Color(1f, 0.8f, 0.3f), smooth: 0.6f, metal: 0.9f),
                iron = Mat("WardenHammer", new Color(0.35f, 0.3f, 0.25f)),
                cloth = Mat("WardenCloth", new Color(0.32f, 0.05f, 0.07f)),
                visor = Mat("WardenVisor", new Color(0.03f, 0.03f, 0.04f)),
                eyes = Mat("WardenEyes", new Color(1f, 0.8f, 0.3f), emission: 3f),
            };
            var boss = BuildWarden(wardenMats);
            boss.arenaCenter = center;
            boss.arenaLight = light;
            var warden = boss.gameObject;

            var bossGroup = GameObject.Find("- Boss -");
            if (bossGroup) warden.transform.SetParent(bossGroup.transform, true);
            SetLayerRecursive(warden, LayerMask.NameToLayer("Enemy"));

            ConfigureDamageable(warden);
            WireBossHealthBar(warden.GetComponent<Damageable>());
            SetTitle(BossTitle);
            UseOwnMusicCopy();

            // ---------- course player: start at the south end, facing the boss ----------
            var player = Object.FindFirstObjectByType<PlayerLogic>();
            if (player)
            {
                player.transform.SetPositionAndRotation(new Vector3(0, 1.1f, -12f), Quaternion.identity);
                EditorUtility.SetDirty(player.transform);
            }
            else Debug.LogWarning("[Sunken Bell] No PlayerLogic found in the template scene.");

            // ---------- save ----------
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = warden;
            Debug.Log("[Sunken Bell] Boss scene built and saved to " + ScenePath + ". Press Play.");
        }

        // ================================================================ course hookups

        static void RemoveByName(string name)
        {
            var go = GameObject.Find(name);
            if (go) Object.DestroyImmediate(go);
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            if (layer < 0) return;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Sets the course Damageable's Inspector values (health, i-frames, hit flash, hit effect).</summary>
        static void ConfigureDamageable(GameObject warden)
        {
            var damageable = warden.GetComponent<Damageable>();
            var so = new SerializedObject(damageable);
            so.FindProperty("maxHealth").intValue = BossMaxHealth;
            so.FindProperty("iTime").floatValue = 0.4f;

            var flash = AssetDatabase.LoadAssetAtPath<Material>("Assets/VFX/Materials/Flash.mat");
            if (flash) so.FindProperty("flashMaterial").objectReferenceValue = flash;

            var effect = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/Prefabs/Damage Effect.prefab");
            if (effect) so.FindProperty("damageEffectPrefab").objectReferenceValue = effect;

            // Flash the armour pieces (not the tiny eye/candle bits).
            var visual = warden.transform.Find("Visual");
            var renderers = new List<Renderer>(visual ? visual.GetComponentsInChildren<Renderer>(true) : new Renderer[0]);
            var list = so.FindProperty("renderers");
            list.arraySize = renderers.Count;
            for (int i = 0; i < renderers.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Hooks the Warden's Damageable to the template's boss health bar (same as the example boss).</summary>
        static void WireBossHealthBar(Damageable damageable)
        {
            Bar bar = null;
            var display = GameObject.Find("Boss Health Display");
            if (display) bar = display.GetComponentInChildren<Bar>(true);
            if (!bar)
            {
                Debug.LogWarning("[Sunken Bell] Couldn't find the 'Boss Health Display' bar; wire Damageable -> Bar by hand.");
                return;
            }

            UnityEventTools.AddPersistentListener(damageable.OnInitialize, bar.SetMax);
            UnityEventTools.AddPersistentListener(damageable.OnHealthChanged, bar.UpdateBar);
            EditorUtility.SetDirty(damageable);
        }

        const string MusicSource = "Assets/Brolive/Music/tell-me-the-truth-260010.ogg";
        const string MusicCopy = Root + "/Audio/Warden Theme (tell-me-the-truth).ogg";

        /// <summary>
        /// The template's BGM plays a track from the instructor's Brolive folder. Copy it into our own folder
        /// and point BGM at the copy, so the exported package still has music even if Brolive isn't in the
        /// final boss-rush project.
        /// </summary>
        static void UseOwnMusicCopy()
        {
            var bgm = GameObject.Find("BGM");
            var source = bgm ? bgm.GetComponent<AudioSource>() : null;
            if (!source) return;

            if (!AssetDatabase.LoadAssetAtPath<AudioClip>(MusicCopy))
            {
                if (!AssetDatabase.LoadAssetAtPath<AudioClip>(MusicSource)) return;
                Directory.CreateDirectory(Root + "/Audio");
                AssetDatabase.Refresh();
                AssetDatabase.CopyAsset(MusicSource, MusicCopy);
                AssetDatabase.Refresh();
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicCopy);
            if (!clip) return;

            var so = new SerializedObject(source);
            var clipProp = so.FindProperty("m_audioClip");
            if (clipProp != null) clipProp.objectReferenceValue = clip;
            var resourceProp = so.FindProperty("m_Resource"); // Unity 6 stores the clip here too
            if (resourceProp != null) resourceProp.objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Renames the boss title on the health bar (it's a TextMeshPro text in the template).</summary>
        static void SetTitle(string title)
        {
            var go = GameObject.Find("Title Text");
            if (!go) return;
            foreach (var c in go.GetComponents<Component>())
            {
                if (!c) continue;
                var so = new SerializedObject(c);
                var text = so.FindProperty("m_text");
                if (text == null) continue;
                text.stringValue = title;
                so.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
        }

        // ================================================================ the Warden

        class WardenMats
        {
            public Material armor, trim, bell, iron, cloth, visor, eyes;
        }

        /// <summary>
        /// The Warden: a 5 m armoured knight with a bell for a crown, a cape, and a two-handed bell-hammer
        /// held in the right hand. Built from primitives on pivots so WardenRig can animate it.
        ///
        /// Warden (CharacterController, BossHealth, WardenBoss, WardenRig)
        ///  └ Visual                 (tilted for stagger / roar / death)
        ///     ├ LeftLeg, RightLeg   (hip pivots, walk cycle)
        ///     └ Torso               (bobs / breathes)
        ///        ├ chest, pauldrons, helmet, eyes, tabard
        ///        ├ Bell             (bell crown, lifts on tolls)
        ///        ├ LeftArm          (swings while walking)
        ///        ├ HammerPivot      (right arm + hammer: raised and slammed by attacks)
        ///        └ CapePivot        (trails behind with speed)
        /// </summary>
        static WardenBoss BuildWarden(WardenMats w)
        {
            var warden = new GameObject("Warden");
            warden.transform.position = new Vector3(0, 0, 12);
            warden.transform.rotation = Quaternion.Euler(0, 180, 0);
            var cc = warden.AddComponent<CharacterController>();
            cc.center = new Vector3(0, 2, 0);
            cc.height = 4;
            cc.radius = 1;

            var visual = Pivot("Visual", warden.transform, Vector3.zero);

            // ----- legs -----
            var leftLeg = Leg("LeftLeg", visual, -0.38f, w);
            var rightLeg = Leg("RightLeg", visual, 0.38f, w);

            // ----- torso (everything above the hips, positions relative to y = 1.75) -----
            var torso = Pivot("Torso", visual, new Vector3(0, 1.75f, 0));
            Part(PrimitiveType.Cube, "Hips", torso, new Vector3(0, 0, 0), new Vector3(1.3f, 0.5f, 0.85f), w.armor);
            Part(PrimitiveType.Cube, "Abdomen", torso, new Vector3(0, 0.38f, 0), new Vector3(1.25f, 0.6f, 0.85f), w.armor);
            Part(PrimitiveType.Cube, "Belt", torso, new Vector3(0, 0.2f, 0), new Vector3(1.4f, 0.16f, 0.95f), w.trim);
            var chest = Part(PrimitiveType.Sphere, "Chest", torso, new Vector3(0, 1.0f, 0), new Vector3(1.75f, 1.35f, 1.15f), w.armor);
            Part(PrimitiveType.Cube, "ChestRidge", torso, new Vector3(0, 1.05f, 0.55f), new Vector3(0.12f, 1.0f, 0.1f), w.trim);
            Part(PrimitiveType.Cube, "TabardFront", torso, new Vector3(0, -0.4f, 0.45f), new Vector3(0.75f, 1.1f, 0.06f), w.cloth);
            Part(PrimitiveType.Cube, "TabardBack", torso, new Vector3(0, -0.4f, -0.45f), new Vector3(0.75f, 1.1f, 0.06f), w.cloth);
            // Little bells hanging from the belt.
            Part(PrimitiveType.Sphere, "BeltBell_L", torso, new Vector3(-0.55f, 0.05f, 0.45f), new Vector3(0.2f, 0.24f, 0.2f), w.trim);
            Part(PrimitiveType.Sphere, "BeltBell_R", torso, new Vector3(0.55f, 0.05f, 0.45f), new Vector3(0.2f, 0.24f, 0.2f), w.trim);

            var pauldronL = Part(PrimitiveType.Sphere, "Pauldron_L", torso, new Vector3(-1.0f, 1.5f, 0), new Vector3(0.95f, 0.65f, 0.95f), w.armor);
            var pauldronR = Part(PrimitiveType.Sphere, "Pauldron_R", torso, new Vector3(1.0f, 1.5f, 0), new Vector3(0.95f, 0.65f, 0.95f), w.armor);
            Part(PrimitiveType.Cylinder, "PauldronRim_L", torso, new Vector3(-1.0f, 1.3f, 0), new Vector3(1.0f, 0.04f, 1.0f), w.trim);
            Part(PrimitiveType.Cylinder, "PauldronRim_R", torso, new Vector3(1.0f, 1.3f, 0), new Vector3(1.0f, 0.04f, 1.0f), w.trim);

            // ----- head: great-helm with a glowing visor -----
            Part(PrimitiveType.Cylinder, "Gorget", torso, new Vector3(0, 1.7f, 0), new Vector3(0.75f, 0.12f, 0.75f), w.trim);
            Part(PrimitiveType.Cylinder, "Helmet", torso, new Vector3(0, 2.1f, 0), new Vector3(0.8f, 0.42f, 0.8f), w.armor);
            Part(PrimitiveType.Cube, "FacePlate", torso, new Vector3(0, 2.1f, 0.36f), new Vector3(0.68f, 0.7f, 0.1f), w.armor);
            Part(PrimitiveType.Cube, "VisorSlit", torso, new Vector3(0, 2.17f, 0.41f), new Vector3(0.56f, 0.08f, 0.04f), w.visor);
            var eyeL = Part(PrimitiveType.Sphere, "Eye_L", torso, new Vector3(-0.14f, 2.17f, 0.43f), new Vector3(0.14f, 0.07f, 0.05f), w.eyes);
            var eyeR = Part(PrimitiveType.Sphere, "Eye_R", torso, new Vector3(0.14f, 2.17f, 0.43f), new Vector3(0.14f, 0.07f, 0.05f), w.eyes);
            Part(PrimitiveType.Cube, "BreathSlit", torso, new Vector3(0, 1.95f, 0.41f), new Vector3(0.06f, 0.22f, 0.04f), w.visor);

            // ----- bell crown (the Warden's "head" bell; tolls by lifting) -----
            var bell = Pivot("Bell", torso, new Vector3(0, 2.7f, 0));
            var bellBody = Part(PrimitiveType.Cylinder, "BellBody", bell, Vector3.zero, new Vector3(1.15f, 0.28f, 1.15f), w.bell);
            var bellDome = Part(PrimitiveType.Sphere, "BellDome", bell, new Vector3(0, 0.28f, 0), new Vector3(1.15f, 0.7f, 1.15f), w.bell);
            var bellLip = Part(PrimitiveType.Cylinder, "BellLip", bell, new Vector3(0, -0.27f, 0), new Vector3(1.35f, 0.04f, 1.35f), w.bell);
            var bellKnob = Part(PrimitiveType.Sphere, "BellKnob", bell, new Vector3(0, 0.66f, 0), new Vector3(0.25f, 0.25f, 0.25f), w.bell);

            // ----- arms -----
            var leftArm = Pivot("LeftArm", torso, new Vector3(-1.05f, 1.3f, 0));
            var gauntletL = Arm(leftArm, w);

            var hammerPivot = Pivot("HammerPivot", torso, new Vector3(1.05f, 1.3f, 0));
            var gauntletR = Arm(hammerPivot, w);
            Part(PrimitiveType.Cylinder, "HammerHandle", hammerPivot, new Vector3(0, -1.95f, 0.05f), new Vector3(0.13f, 0.7f, 0.13f), w.iron);
            var hammerHead = Part(PrimitiveType.Cube, "HammerHead", hammerPivot, new Vector3(0, -2.7f, 0.05f), new Vector3(0.7f, 0.7f, 1.3f), w.iron);
            Part(PrimitiveType.Cube, "HammerBand_F", hammerPivot, new Vector3(0, -2.7f, 0.45f), new Vector3(0.76f, 0.76f, 0.12f), w.trim);
            Part(PrimitiveType.Cube, "HammerBand_B", hammerPivot, new Vector3(0, -2.7f, -0.35f), new Vector3(0.76f, 0.76f, 0.12f), w.trim);

            // ----- cape -----
            var cape = Pivot("CapePivot", torso, new Vector3(0, 1.45f, -0.58f));
            Part(PrimitiveType.Cube, "Collar", cape, new Vector3(0, 0.05f, 0.05f), new Vector3(1.7f, 0.3f, 0.25f), w.cloth);
            Part(PrimitiveType.Cube, "Cape", cape, new Vector3(0, -1.3f, 0), new Vector3(1.6f, 2.6f, 0.06f), w.cloth);

            // ----- key light: follows the boss and lights its front so it reads against the dark arena -----
            var key = Pivot("BossKeyLight", warden.transform, new Vector3(0, 4.5f, 2.8f)).gameObject.AddComponent<Light>();
            key.type = LightType.Point;
            key.shadows = LightShadows.None;
            key.color = new Color(0.8f, 0.85f, 1f);
            key.range = 9f;
            key.intensity = 3f;

            // ----- components -----
            warden.AddComponent<BossHealth>();
            var boss = warden.AddComponent<WardenBoss>();
            boss.visualRoot = visual;
            boss.bellVisual = bell;
            boss.hammerPivot = hammerPivot;
            boss.glowRenderers = new[]
            {
                R(chest), R(pauldronL), R(pauldronR), R(gauntletL), R(gauntletR), R(hammerHead)
            };
            boss.bellRenderers = new[] { R(bellBody), R(bellDome), R(bellLip), R(bellKnob) };

            warden.AddComponent<WardenDebugHUD>();

            var rig = warden.AddComponent<WardenRig>();
            rig.torso = torso;
            rig.leftLeg = leftLeg;
            rig.rightLeg = rightLeg;
            rig.leftArm = leftArm;
            rig.cape = cape;
            rig.eyeRenderers = new[] { R(eyeL), R(eyeR) };

            return boss;
        }

        static Transform Leg(string name, Transform visual, float x, WardenMats w)
        {
            var hip = Pivot(name, visual, new Vector3(x, 1.6f, 0));
            Part(PrimitiveType.Cube, "Thigh", hip, new Vector3(0, -0.42f, 0), new Vector3(0.5f, 0.85f, 0.55f), w.armor);
            Part(PrimitiveType.Sphere, "Knee", hip, new Vector3(0, -0.85f, 0.12f), new Vector3(0.42f, 0.42f, 0.42f), w.trim);
            Part(PrimitiveType.Cube, "Greave", hip, new Vector3(0, -1.2f, 0.02f), new Vector3(0.46f, 0.7f, 0.5f), w.armor);
            Part(PrimitiveType.Cube, "Boot", hip, new Vector3(0, -1.5f, 0.12f), new Vector3(0.55f, 0.25f, 0.85f), w.iron);
            return hip;
        }

        /// <summary>Upper arm, elbow, gauntlet and fist hanging from a shoulder pivot. Returns the gauntlet.</summary>
        static GameObject Arm(Transform shoulder, WardenMats w)
        {
            Part(PrimitiveType.Cube, "UpperArm", shoulder, new Vector3(0, -0.45f, 0), new Vector3(0.42f, 0.85f, 0.45f), w.armor);
            Part(PrimitiveType.Sphere, "Elbow", shoulder, new Vector3(0, -0.9f, 0), new Vector3(0.4f, 0.4f, 0.4f), w.trim);
            var gauntlet = Part(PrimitiveType.Cube, "Gauntlet", shoulder, new Vector3(0, -1.3f, 0.03f), new Vector3(0.46f, 0.75f, 0.5f), w.armor);
            Part(PrimitiveType.Sphere, "Fist", shoulder, new Vector3(0, -1.75f, 0.05f), new Vector3(0.48f, 0.48f, 0.48f), w.iron);
            return gauntlet;
        }

        static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static Renderer R(GameObject go) => go.GetComponent<Renderer>();

        // ================================================================ level pieces

        class Mats
        {
            public Material floor, inlay, water, wall, buttress, window, windowWarm, pillar, bronze, wood, rubble, wax, flame, altar;
        }

        /// <summary>Round stone floor under a sheet of shallow water.</summary>
        static void BuildFloor(Transform level, Mats m)
        {
            Solid(PrimitiveType.Cylinder, "Floor", level, new Vector3(0, -0.5f, 0), new Vector3(46, 0.5f, 46), m.floor);

            // Gold inlay rings on the floor (decor): read as "this arena is a giant bell seen from above".
            Decor(PrimitiveType.Cylinder, "Inlay_Outer", level, new Vector3(0, 0.005f, 0), new Vector3(30, 0.005f, 30), m.inlay);
            Decor(PrimitiveType.Cylinder, "Inlay_OuterFill", level, new Vector3(0, 0.008f, 0), new Vector3(29.4f, 0.005f, 29.4f), m.floor);

            // Water sits just above the floor so telegraph decals (at 6 cm) still show on top of it.
            Decor(PrimitiveType.Cylinder, "Water", level, new Vector3(0, 0.03f, 0), new Vector3(ArenaRadius * 2 + 0.6f, 0.005f, ArenaRadius * 2 + 0.6f), m.water);
        }

        /// <summary>Ring of wall segments with buttresses and glowing stained-glass windows.</summary>
        static void BuildWalls(Transform level, Mats m)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(level);

            const int segments = 36;
            float segWidth = 2f * Mathf.PI * (ArenaRadius + 0.5f) / segments + 0.3f;

            for (int i = 0; i < segments; i++)
            {
                float angle = i * 360f / segments;
                Quaternion rot = Quaternion.Euler(0, angle, 0);
                Vector3 outward = rot * Vector3.forward;

                var seg = Solid(PrimitiveType.Cube, $"Wall_{i:00}", walls, outward * (ArenaRadius + 0.5f) + Vector3.up * (WallHeight / 2f),
                    new Vector3(segWidth, WallHeight, 1f), m.wall);
                seg.transform.rotation = rot;

                if (i % 3 == 0)
                {
                    // Buttress column
                    var b = Solid(PrimitiveType.Cube, $"Buttress_{i:00}", walls, outward * (ArenaRadius - 0.3f) + Vector3.up * (WallHeight / 2f + 0.5f),
                        new Vector3(1.4f, WallHeight + 1f, 1.2f), m.buttress);
                    b.transform.rotation = rot;
                }
                else if (i % 3 == 1)
                {
                    // Tall stained-glass window (decor), warm ones behind the altar.
                    bool north = angle < 40f || angle > 320f;
                    var w = Decor(PrimitiveType.Cube, $"Window_{i:00}", walls, outward * (ArenaRadius - 0.02f) + Vector3.up * (WallHeight * 0.5f),
                        new Vector3(1.4f, WallHeight * 0.5f, 0.05f), north ? m.windowWarm : m.window);
                    w.transform.rotation = rot;
                    var arch = Decor(PrimitiveType.Cylinder, $"WindowArch_{i:00}", walls, outward * (ArenaRadius - 0.02f) + Vector3.up * (WallHeight * 0.75f),
                        new Vector3(1.4f, 0.025f, 1.4f), north ? m.windowWarm : m.window);
                    arch.transform.rotation = rot * Quaternion.Euler(90, 0, 0);
                }
            }

            // Wall cap so the top edge reads as a ledge.
            for (int i = 0; i < segments; i++)
            {
                Quaternion rot = Quaternion.Euler(0, i * 360f / segments, 0);
                var cap = Decor(PrimitiveType.Cube, $"Cap_{i:00}", walls, rot * Vector3.forward * (ArenaRadius + 0.3f) + Vector3.up * WallHeight,
                    new Vector3(segWidth, 0.4f, 1.6f), m.buttress);
                cap.transform.rotation = rot;
            }
        }

        /// <summary>Low central dais where Requiem Toll is cast, ringed with candles.</summary>
        static void BuildDais(Transform level, Mats m)
        {
            var dais = new GameObject("Dais").transform;
            dais.SetParent(level);

            // Rises just above the water (4 cm) but stays under the telegraph decals (6 cm),
            // so red warnings under the boss are never hidden when it stands here.
            Decor(PrimitiveType.Cylinder, "DaisStone", dais, new Vector3(0, 0.005f, 0), new Vector3(7, 0.035f, 7), m.altar);
            Decor(PrimitiveType.Cylinder, "DaisInlay", dais, new Vector3(0, 0.041f, 0), new Vector3(5.2f, 0.002f, 5.2f), m.inlay);
            Decor(PrimitiveType.Cylinder, "DaisInlayFill", dais, new Vector3(0, 0.043f, 0), new Vector3(4.8f, 0.002f, 4.8f), m.altar);

            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Quaternion.Euler(0, i * 45f + 22.5f, 0) * Vector3.forward * 4.3f;
                Candle(dais, p, m, 0.35f + (i % 3) * 0.12f);
            }
        }

        /// <summary>The four bell pillars: the fight's key mechanic. Each has a small bell hanging from a crossbeam.</summary>
        static void BuildPillars(Transform level, Mats m)
        {
            var pillars = new GameObject("BellPillars").transform;
            pillars.SetParent(level);

            int n = 0;
            foreach (var p in new[] { new Vector3(8, 3, 8), new Vector3(-8, 3, 8), new Vector3(8, 3, -8), new Vector3(-8, 3, -8) })
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"BellPillar_{++n}";
                pillar.transform.SetParent(pillars);
                pillar.transform.position = p;
                pillar.transform.localScale = new Vector3(2, 3, 2);
                pillar.GetComponent<Renderer>().sharedMaterial = m.pillar;
                pillar.AddComponent<BellPillar>();

                // Decor children (scale with the pillar, so they collapse onto the stump when it breaks).
                Decor(PrimitiveType.Cylinder, "Base", pillar.transform, new Vector3(0, -0.93f, 0), new Vector3(1.25f, 0.08f, 1.25f), m.buttress, local: true);
                Decor(PrimitiveType.Cylinder, "Capital", pillar.transform, new Vector3(0, 0.95f, 0), new Vector3(1.3f, 0.06f, 1.3f), m.buttress, local: true);
                Decor(PrimitiveType.Cube, "Crossbeam", pillar.transform, new Vector3(0, 1.05f, 0), new Vector3(1.6f, 0.06f, 0.25f), m.wood, local: true);
                Decor(PrimitiveType.Sphere, "HangingBell", pillar.transform, new Vector3(0.6f, 0.93f, 0), new Vector3(0.35f, 0.12f, 0.35f), m.bronze, local: true);

                // Warm light on each pillar so they read as "important" at a glance.
                var lightGo = new GameObject("PillarLight");
                lightGo.transform.SetParent(pillars);
                lightGo.transform.position = new Vector3(p.x * 0.85f, 2.2f, p.z * 0.85f);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None; // keeps the shadow atlas small
                l.color = new Color(1f, 0.65f, 0.35f);
                l.range = 7f;
                l.intensity = 2.5f;

                Candle(pillars, new Vector3(p.x * 0.82f, 0, p.z * 0.82f), m, 0.5f);
            }
        }

        /// <summary>Ruined pews in the east and west aisles: low cover, jumpable, block Chime Bolts.</summary>
        static void BuildPews(Transform level, Mats m)
        {
            var pews = new GameObject("Pews").transform;
            pews.SetParent(level);

            float[] rows = { -6f, -2.5f, 1f, 4.5f };
            // Small per-pew twists so they look abandoned, plus one knocked over on each side.
            float[] twist = { 4f, -7f, 2f, 11f };

            foreach (float side in new[] { -1f, 1f })
            {
                for (int r = 0; r < rows.Length; r++)
                {
                    bool toppled = r == 2;
                    var pew = new GameObject($"Pew_{(side < 0 ? "W" : "E")}{r + 1}").transform;
                    pew.SetParent(pews);
                    pew.position = new Vector3(side * 14.5f, 0, rows[r]);
                    pew.rotation = Quaternion.Euler(toppled ? 80f * side : 0f, twist[r] * side, 0);
                    if (toppled) pew.position += Vector3.up * 0.25f;

                    Solid(PrimitiveType.Cube, "Seat", pew, new Vector3(0, 0.45f, 0), new Vector3(4.5f, 0.15f, 0.9f), m.wood, local: true);
                    Solid(PrimitiveType.Cube, "Back", pew, new Vector3(0, 0.8f, 0.4f), new Vector3(4.5f, 0.85f, 0.12f), m.wood, local: true);
                    Solid(PrimitiveType.Cube, "LegL", pew, new Vector3(-2f, 0.2f, 0), new Vector3(0.12f, 0.4f, 0.8f), m.wood, local: true);
                    Solid(PrimitiveType.Cube, "LegR", pew, new Vector3(2f, 0.2f, 0), new Vector3(0.12f, 0.4f, 0.8f), m.wood, local: true);
                }
            }
        }

        /// <summary>North altar: steps, altar table and a huge cracked bell - the Warden's throne.</summary>
        static void BuildAltar(Transform level, Mats m)
        {
            var altar = new GameObject("Altar").transform;
            altar.SetParent(level);

            Solid(PrimitiveType.Cube, "Step1", altar, new Vector3(0, 0.15f, 17.6f), new Vector3(10f, 0.3f, 2.2f), m.altar);
            Solid(PrimitiveType.Cube, "Step2", altar, new Vector3(0, 0.45f, 18.6f), new Vector3(8f, 0.3f, 2f), m.altar);
            Solid(PrimitiveType.Cube, "AltarTable", altar, new Vector3(0, 1.1f, 18.9f), new Vector3(3.2f, 1f, 1.3f), m.altar);
            Decor(PrimitiveType.Cube, "AltarCloth", altar, new Vector3(0, 1.62f, 18.9f), new Vector3(3.3f, 0.04f, 1.4f), m.windowWarm);

            // The great bell, cracked and half-sunk, leaning against the wall behind the altar.
            var greatBell = Solid(PrimitiveType.Cylinder, "GreatBell", altar, new Vector3(0, 3.2f, 19.9f), new Vector3(3.6f, 2.2f, 3.6f), m.bronze);
            greatBell.transform.rotation = Quaternion.Euler(-12f, 0, 6f);
            Decor(PrimitiveType.Sphere, "GreatBellDome", greatBell.transform, new Vector3(0, 1f, 0), new Vector3(1f, 0.55f, 1f), m.bronze, local: true);
            Decor(PrimitiveType.Cylinder, "GreatBellLip", greatBell.transform, new Vector3(0, -1f, 0), new Vector3(1.15f, 0.05f, 1.15f), m.bronze, local: true);
            var crack = Decor(PrimitiveType.Cube, "Crack", greatBell.transform, new Vector3(0.1f, 0.1f, -0.49f), new Vector3(0.05f, 1.6f, 0.02f), m.flame, local: true);
            crack.transform.localRotation = Quaternion.Euler(0, 0, 14f);

            Candle(altar, new Vector3(-1.2f, 1.6f, 18.9f), m, 0.3f);
            Candle(altar, new Vector3(1.2f, 1.6f, 18.9f), m, 0.4f);

            var lightGo = new GameObject("AltarLight");
            lightGo.transform.SetParent(altar);
            lightGo.transform.position = new Vector3(0, 4f, 16.5f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None; // keeps the shadow atlas small
            l.color = new Color(1f, 0.5f, 0.35f);
            l.range = 10f;
            l.intensity = 3f;
        }

        /// <summary>Fallen masonry near the walls (keeps the centre open for the fight).</summary>
        static void BuildRubble(Transform level, Mats m)
        {
            var rubble = new GameObject("Rubble").transform;
            rubble.SetParent(level);

            var chunks = new (Vector3 pos, Vector3 size, Vector3 rot)[]
            {
                (new Vector3(-6f, 0.4f, -17.5f), new Vector3(1.6f, 0.8f, 1.2f), new Vector3(0, 25, 8)),
                (new Vector3(-4.6f, 0.25f, -18.4f), new Vector3(0.9f, 0.5f, 0.8f), new Vector3(10, 60, 0)),
                (new Vector3(7f, 0.35f, -17f), new Vector3(1.3f, 0.7f, 1.3f), new Vector3(0, -15, -6)),
                (new Vector3(17.5f, 0.5f, -9f), new Vector3(1.8f, 1f, 1.4f), new Vector3(5, 40, 0)),
                (new Vector3(-17.8f, 0.4f, 9.5f), new Vector3(1.5f, 0.8f, 1.5f), new Vector3(0, 70, 10)),
                (new Vector3(16.5f, 0.3f, 11f), new Vector3(1f, 0.6f, 1.1f), new Vector3(0, 10, 0)),
                // A fallen column lying in the south-west.
                (new Vector3(-12.5f, 0.45f, -13.5f), new Vector3(0.9f, 3.2f, 0.9f), new Vector3(90, 45, 0)),
            };

            int i = 0;
            foreach (var c in chunks)
            {
                bool column = c.size.y > 3f;
                var go = Solid(column ? PrimitiveType.Cylinder : PrimitiveType.Cube, $"Rubble_{++i}", rubble, c.pos, c.size, column ? m.pillar : m.rubble);
                go.transform.rotation = Quaternion.Euler(c.rot);
            }
        }

        /// <summary>Moonlight through the windows, dark-blue ambience, and fog.</summary>
        static Light BuildLighting(Transform level, Mats m)
        {
            // Must be the scene's directional light (not one of the pillar/altar point lights built earlier).
            Light sun = null;
            foreach (var candidate in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (candidate.type == LightType.Directional) { sun = candidate; break; }
            if (sun)
            {
                sun.name = "Moonlight";
                sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
                sun.color = new Color(0.6f, 0.7f, 1f);
                sun.intensity = 0.9f;
                sun.shadows = LightShadows.Soft;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.13f, 0.15f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.skybox = null;

            return sun;
        }

        static void Candle(Transform parent, Vector3 pos, Mats m, float height)
        {
            Decor(PrimitiveType.Cylinder, "Candle", parent, pos + Vector3.up * (height / 2f), new Vector3(0.18f, height / 2f, 0.18f), m.wax);
            Decor(PrimitiveType.Sphere, "Flame", parent, pos + Vector3.up * (height + 0.08f), new Vector3(0.1f, 0.16f, 0.1f), m.flame);
        }

        // ================================================================ helpers

        static Material Mat(string name, Color color, float smooth = 0.2f, float metal = 0f, float emission = 0f, bool transparent = false)
        {
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", metal);

            if (emission > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Primitive with a collider. Cylinders get a MeshCollider (the default capsule is the wrong shape).</summary>
        static GameObject Solid(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool local = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, !local);
            if (local) go.transform.localPosition = pos; else go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            if (type == PrimitiveType.Cylinder)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = true;
            }
            return go;
        }

        /// <summary>Visual-only primitive (collider removed, no shadows for the tiny bits).</summary>
        static GameObject Decor(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool local = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, !local);
            if (local) go.transform.localPosition = pos; else go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Visual-only primitive parented in local space (used for the Warden and player parts).</summary>
        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            return Decor(type, name, parent, localPos, scale, mat, local: true);
        }

        [MenuItem("Tools/Sunken Bell/Fix Build Scene Order")]
        static void FixBuildSceneOrder() => AddToBuildSettings(ScenePath);

        /// <summary>
        /// Puts the boss scene directly before the end screen in the build scene list, so
        /// GameManager.GoToNextLevel (which loads buildIndex + 1) goes to the end screen when the Warden dies.
        /// Re-orders it if it is already in the list in the wrong place.
        /// </summary>
        static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);

            int end = scenes.FindIndex(s => s.path.Contains("End Screen"));
            if (end < 0)
            {
                // No end screen in the list: add it back after the boss so there is always a "next level".
                var endScene = AssetDatabase.FindAssets("Temp End Screen t:Scene");
                scenes.Add(new EditorBuildSettingsScene(path, true));
                if (endScene.Length > 0)
                    scenes.Add(new EditorBuildSettingsScene(AssetDatabase.GUIDToAssetPath(endScene[0]), true));
            }
            else
            {
                scenes[end] = new EditorBuildSettingsScene(scenes[end].path, true); // make sure it is enabled
                scenes.Insert(end, new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();

            var order = new System.Text.StringBuilder("[Sunken Bell] Build scene order:");
            int index = 0;
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) order.Append($"\n  {index++}: {s.path}");
            Debug.Log(order.ToString());
        }
    }
}
