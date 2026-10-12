using System.Collections.Generic;
using StarterAssets;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Bygger hela prototypscenen automatiskt: Tools → Build Prototype Scene.
///
/// Gör följande:
///  1. Skapar lager, material, prefabs och de tre killstreak-assets (bara om de saknas,
///     så dina ändringar i namn/kills skrivs aldrig över).
///  2. Bygger en gata med korsning, husfasader, gatlampor, skydd och osynliga kartgränser.
///  3. Lägger ut spelare (Starter Assets), kameror, fiende-spawner, managers och HUD.
///  4. Bakar NavMesh och sparar scenen i Assets/_Game/Scenes/Prototype.unity.
///
/// OBS: Scenen skrivs över varje gång du kör byggaren. Ändringar i prefabs och
/// killstreak-assets behålls däremot. "Tools → Rebuild Prototype Prefabs" tvingar fram nya prefabs.
/// </summary>
public static class PrototypeSceneBuilder
{
    // ---------- Sökvägar ----------
    const string GameRoot = "Assets/_Game";
    const string MaterialDir = GameRoot + "/Materials";
    const string PrefabDir = GameRoot + "/Prefabs";
    const string KillstreakDir = GameRoot + "/ScriptableObjects";
    const string SceneDir = GameRoot + "/Scenes";
    const string ScenePath = SceneDir + "/Prototype.unity";
    const string NavMeshPath = SceneDir + "/Prototype_NavMesh.asset";

    // ---------- Lager ----------
    const string LayerPlayer = "Player";
    const string LayerPlayerBody = "PlayerBody";
    const string LayerViewmodel = "Viewmodel";
    const string LayerMinimap = "MinimapIcon";
    const string LayerBots = "Bots";

    // ---------- Kartans mått (meter) ----------
    const float RoadHalfWidth = 5f;      // vägen är 10 m bred
    const float BuildingStart = 8f;      // husen börjar 8 m från mitten
    const float BuildingDepth = 12f;
    const float StreetEnd = 70f;         // husraderna slutar här
    const float MapEdge = 73f;           // osynliga väggar

    // ---------- Material ----------
    static Material matGround, matRoad, matSidewalk, matLine, matShopWindow;
    static Material[] matBuildings, matParkedCars;
    static Material matEnemy, matEnemyHead, matAlly, matAllyHead, matGun, matBlack;
    static Material matBlipEnemy, matBlipAlly;
    static Material matCar, matCarGlass, matWheel, matHeadlight;
    static Material matLampPost, matLampHead, matBarrier, matCrate;

    // ---------- Prefabs ----------
    static EnemyBot enemyPrefab;
    static AllyBot allyPrefab;
    static UavEffect uavPrefab;
    static CallCrewEffect crewPrefab;
    static CarDriveByEffect carPrefab;

    // =====================================================================
    // Menyval
    // =====================================================================

    [MenuItem("Tools/Build Prototype Scene")]
    public static void BuildScene()
    {
        // Fråga om användaren vill spara den öppna scenen först.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        GameObject playerPrefab = FindPlayerArmaturePrefab();
        if (playerPrefab == null)
        {
            EditorUtility.DisplayDialog("Starter Assets saknas",
                "Hittade ingen PlayerArmature-prefab med ThirdPersonController.\n\n" +
                "Importera \"Starter Assets – Third Person\" från Package Manager (My Assets) och försök igen.",
                "OK");
            return;
        }

        if (GraphicsSettings.defaultRenderPipeline == null)
        {
            Debug.LogWarning("Projektet verkar inte använda URP. Materialen kan bli rosa. Se README.");
        }

        EnsureFolders();
        EnsureLayers();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateMaterials();
        CreatePrefabs(false);
        List<KillstreakDefinition> killstreaks = CreateKillstreaks();

        BuildLighting();
        NavMeshSurface surface = BuildEnvironment();
        Points points = BuildPoints();

        GameObject player = BuildPlayer(playerPrefab, points.playerSpawns[0]);
        CameraRig rig = BuildCameras(player);
        GameObject managers = BuildManagers(player, points, killstreaks);
        BuildHud(player, rig);

        // Spara först så att scenen har en sökväg, baka sedan NavMesh.
        EditorSceneManager.SaveScene(scene, ScenePath);
        BakeNavMesh(surface);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings();

        Selection.activeGameObject = player;
        Debug.Log("<b>Prototypscenen är byggd!</b> Tryck Play. Sparad i " + ScenePath);
    }

    [MenuItem("Tools/Rebuild Prototype Prefabs")]
    public static void RebuildPrefabs()
    {
        EnsureFolders();
        EnsureLayers();
        CreateMaterials();
        CreatePrefabs(true);
        CreateKillstreaks();
        AssetDatabase.SaveAssets();
        Debug.Log("Prefabs återskapade i " + PrefabDir);
    }

    // =====================================================================
    // Förberedelser: mappar, lager, material
    // =====================================================================

    static void EnsureFolders()
    {
        EnsureFolder("Assets", "_Game");
        EnsureFolder(GameRoot, "Materials");
        EnsureFolder(GameRoot, "Prefabs");
        EnsureFolder(GameRoot, "ScriptableObjects");
        EnsureFolder(GameRoot, "Scenes");
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    /// <summary>Lägger till våra lager i Project Settings → Tags and Layers om de saknas.</summary>
    static void EnsureLayers()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        foreach (string layerName in new[] { LayerPlayer, LayerPlayerBody, LayerViewmodel, LayerMinimap, LayerBots })
        {
            bool exists = false;
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName) { exists = true; break; }
            }
            if (exists) continue;

            // Lager 0–7 är Unitys egna, vi använder 8 och uppåt.
            bool added = false;
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(slot.stringValue))
                {
                    slot.stringValue = layerName;
                    added = true;
                    break;
                }
            }
            if (!added) Debug.LogError("Inga lediga lager för " + layerName);
        }
        tagManager.ApplyModifiedProperties();
    }

    static int Layer(string name) => LayerMask.NameToLayer(name);

    /// <summary>Allt som skott kan träffa: allt utom UI, kroppsgrafik, viewmodel och minimap-prickar.</summary>
    static LayerMask ShotMask()
    {
        int mask = ~0;
        mask &= ~(1 << 2); // Ignore Raycast
        mask &= ~(1 << 5); // UI
        foreach (string n in new[] { LayerPlayerBody, LayerViewmodel, LayerMinimap })
        {
            int l = Layer(n);
            if (l >= 0) mask &= ~(1 << l);
        }
        return mask;
    }

    static void CreateMaterials()
    {
        matGround = Mat("Ground", new Color(0.30f, 0.32f, 0.29f));
        matRoad = Mat("Asphalt", new Color(0.17f, 0.17f, 0.19f));
        matSidewalk = Mat("Sidewalk", new Color(0.48f, 0.48f, 0.47f));
        matLine = Mat("RoadLine", new Color(0.9f, 0.9f, 0.85f));
        matShopWindow = Mat("ShopWindow", new Color(0.08f, 0.1f, 0.14f), false, new Color(0.05f, 0.08f, 0.12f));

        matBuildings = new[]
        {
            Mat("Building_Beige", new Color(0.76f, 0.7f, 0.58f)),
            Mat("Building_Ochre", new Color(0.72f, 0.55f, 0.3f)),
            Mat("Building_Brick", new Color(0.55f, 0.3f, 0.24f)),
            Mat("Building_Grey", new Color(0.5f, 0.52f, 0.55f)),
            Mat("Building_PaleYellow", new Color(0.85f, 0.8f, 0.55f)),
        };
        matParkedCars = new[]
        {
            Mat("ParkedCar_White", new Color(0.85f, 0.85f, 0.85f)),
            Mat("ParkedCar_Blue", new Color(0.15f, 0.25f, 0.45f)),
            Mat("ParkedCar_Red", new Color(0.5f, 0.1f, 0.1f)),
        };

        matEnemy = Mat("Enemy", new Color(0.85f, 0.15f, 0.15f));
        matEnemyHead = Mat("EnemyHead", new Color(0.55f, 0.05f, 0.05f));
        matAlly = Mat("Ally", new Color(0.2f, 0.45f, 0.95f));
        matAllyHead = Mat("AllyHead", new Color(0.1f, 0.25f, 0.6f));
        matGun = Mat("Gun", new Color(0.08f, 0.08f, 0.09f));
        matBlack = Mat("Black", new Color(0.02f, 0.02f, 0.02f));
        matBlipEnemy = Mat("Blip_Enemy", new Color(1f, 0.1f, 0.1f), true);
        matBlipAlly = Mat("Blip_Ally", new Color(0.3f, 0.65f, 1f), true);

        matCar = Mat("Car_NardoGrey", new Color(0.55f, 0.57f, 0.58f));
        matCarGlass = Mat("Car_Glass", new Color(0.08f, 0.1f, 0.12f));
        matWheel = Mat("Car_Wheel", new Color(0.04f, 0.04f, 0.04f));
        matHeadlight = Mat("Car_Headlight", Color.white, false, new Color(2f, 2f, 1.8f));

        matLampPost = Mat("LampPost", new Color(0.15f, 0.16f, 0.17f));
        matLampHead = Mat("LampHead", new Color(1f, 0.9f, 0.7f), false, new Color(3f, 2.4f, 1.4f));
        matBarrier = Mat("Barrier", new Color(0.65f, 0.65f, 0.62f));
        matCrate = Mat("Crate", new Color(0.45f, 0.33f, 0.2f));
        AssetDatabase.SaveAssets();
    }

    /// <summary>Hämtar eller skapar ett material som en asset (så att prefabs kan använda det).</summary>
    static Material Mat(string name, Color color, bool unlit = false, Color? emission = null)
    {
        string path = $"{MaterialDir}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find(unlit ? "Unlit/Color" : "Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }

        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // Hjälpfunktioner för att skapa geometri
    // =====================================================================

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
                           Vector3 localScale, Material material, bool keepCollider = true)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Empty(string name, Transform parent, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go;
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        if (layer < 0) return;
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }

    static void NoShadows(GameObject go)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

    // =====================================================================
    // Prefabs
    // =====================================================================

    static void CreatePrefabs(bool force)
    {
        enemyPrefab = LoadPrefab<EnemyBot>("Enemy");
        if (force || enemyPrefab == null) enemyPrefab = SavePrefab<EnemyBot>(BuildBot("Enemy", true), "Enemy");

        allyPrefab = LoadPrefab<AllyBot>("Ally");
        if (force || allyPrefab == null) allyPrefab = SavePrefab<AllyBot>(BuildBot("Ally", false), "Ally");

        uavPrefab = LoadPrefab<UavEffect>("Effect_UAV");
        if (force || uavPrefab == null)
        {
            GameObject go = new GameObject("Effect_UAV");
            go.AddComponent<UavEffect>();
            uavPrefab = SavePrefab<UavEffect>(go, "Effect_UAV");
        }

        crewPrefab = LoadPrefab<CallCrewEffect>("Effect_CallCrew");
        if (force || crewPrefab == null)
        {
            GameObject go = new GameObject("Effect_CallCrew");
            CallCrewEffect crew = go.AddComponent<CallCrewEffect>();
            crew.allyPrefab = allyPrefab;
            crewPrefab = SavePrefab<CallCrewEffect>(go, "Effect_CallCrew");
        }

        carPrefab = LoadPrefab<CarDriveByEffect>("Effect_RS6");
        if (force || carPrefab == null) carPrefab = SavePrefab<CarDriveByEffect>(BuildCar(), "Effect_RS6");
    }

    static T LoadPrefab<T>(string fileName) where T : Component
    {
        GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{fileName}.prefab");
        return go != null ? go.GetComponent<T>() : null;
    }

    static T SavePrefab<T>(GameObject go, string fileName) where T : Component
    {
        GameObject asset = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{fileName}.prefab");
        Object.DestroyImmediate(go);
        return asset.GetComponent<T>();
    }

    /// <summary>Kapsel-bot: röd (fiende) eller blå (allierad), med separat huvud-hitbox.</summary>
    static GameObject BuildBot(string name, bool enemy)
    {
        GameObject root = new GameObject(name);

        GameObject body = Prim(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 0.85f, 0f),
                               new Vector3(0.9f, 0.85f, 0.9f), enemy ? matEnemy : matAlly);
        GameObject head = Prim(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.95f, 0f),
                               Vector3.one * 0.5f, enemy ? matEnemyHead : matAllyHead);
        Prim(PrimitiveType.Cube, "Visor", head.transform, new Vector3(0f, 0.05f, 0.38f), new Vector3(0.8f, 0.25f, 0.35f), matBlack, false);
        Prim(PrimitiveType.Cube, "Gun", root.transform, new Vector3(0.35f, 1.25f, 0.45f), new Vector3(0.12f, 0.15f, 0.6f), matGun, false);

        GameObject muzzle = Empty("Muzzle", root.transform, new Vector3(0.35f, 1.28f, 0.8f));
        muzzle.AddComponent<LineRenderer>();
        TracerLine tracer = muzzle.AddComponent<TracerLine>();
        if (!enemy) tracer.color = new Color(0.5f, 0.8f, 1f);

        SetLayerRecursive(root, Layer(LayerBots));

        // Minimap-prick: bara minimap-kameran ser lagret MinimapIcon.
        GameObject blip = Prim(PrimitiveType.Sphere, "MinimapBlip", root.transform, new Vector3(0f, 40f, 0f),
                               new Vector3(3f, 0.2f, 3f), enemy ? matBlipEnemy : matBlipAlly, false);
        blip.layer = Layer(LayerMinimap);
        NoShadows(blip);

        TeamMember member = root.AddComponent<TeamMember>();
        member.team = enemy ? Team.Enemy : Team.Player;
        member.displayName = enemy ? "Fiende" : "Grabb";
        member.aimHeight = 1.3f;

        Health health = root.AddComponent<Health>();
        health.maxHealth = enemy ? 100f : 150f;

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.45f;
        agent.height = 2.2f;
        agent.speed = 3.5f;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0.5f;

        Hitbox bodyHitbox = body.AddComponent<Hitbox>();
        bodyHitbox.owner = health;
        bodyHitbox.damageMultiplier = 1f;

        Hitbox headHitbox = head.AddComponent<Hitbox>();
        headHitbox.owner = health;
        headHitbox.isHead = true;
        headHitbox.damageMultiplier = 2f; // headshot = dubbel skada

        AudioSource audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.maxDistance = 60f;

        MinimapBlip blipComponent = root.AddComponent<MinimapBlip>();
        blipComponent.blipRenderer = blip.GetComponent<Renderer>();
        blipComponent.onlyVisibleDuringUav = enemy;

        BotBase bot = enemy ? root.AddComponent<EnemyBot>() : (BotBase)root.AddComponent<AllyBot>();
        bot.muzzle = muzzle.transform;
        bot.tracer = tracer;
        bot.audioSource = audio;
        bot.hitMask = ShotMask();
        if (!enemy)
        {
            // Grabbarna är lite vassare än fienderna.
            bot.detectRange = 22f;
            bot.damage = 20f;
            bot.spreadDegrees = 2.5f;
            bot.fireInterval = 0.3f;
        }
        return root;
    }

    /// <summary>RS6an: avlång låda med fyra hjul, kulsprutor på sidorna. Inga colliders.</summary>
    static GameObject BuildCar()
    {
        GameObject root = new GameObject("Effect_RS6");
        Transform car = Empty("Car", root.transform, Vector3.zero).transform;

        Prim(PrimitiveType.Cube, "Body", car, new Vector3(0f, 0.65f, 0f), new Vector3(1.95f, 0.7f, 4.7f), matCar, false);
        Prim(PrimitiveType.Cube, "Cabin", car, new Vector3(0f, 1.25f, -0.3f), new Vector3(1.7f, 0.55f, 2.5f), matCarGlass, false);
        Prim(PrimitiveType.Cube, "Headlight_L", car, new Vector3(-0.65f, 0.72f, 2.36f), new Vector3(0.45f, 0.14f, 0.05f), matHeadlight, false);
        Prim(PrimitiveType.Cube, "Headlight_R", car, new Vector3(0.65f, 0.72f, 2.36f), new Vector3(0.45f, 0.14f, 0.05f), matHeadlight, false);

        List<Transform> wheels = new List<Transform>();
        foreach (Vector2 p in new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1) })
        {
            GameObject wheel = Prim(PrimitiveType.Cylinder, "Wheel", car, new Vector3(p.x * 0.95f, 0.35f, p.y * 1.5f),
                                    new Vector3(0.7f, 0.12f, 0.7f), matWheel, false);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // lägg cylindern på sidan
            wheels.Add(wheel.transform);
        }

        GameObject leftGun = Empty("Gun_Left", root.transform, new Vector3(-1.05f, 1.3f, 0.2f));
        leftGun.AddComponent<LineRenderer>();
        GameObject rightGun = Empty("Gun_Right", root.transform, new Vector3(1.05f, 1.3f, 0.2f));
        rightGun.AddComponent<LineRenderer>();

        AudioSource audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.maxDistance = 80f;
        audio.rolloffMode = AudioRolloffMode.Linear;

        CarDriveByEffect effect = root.AddComponent<CarDriveByEffect>();
        effect.leftGun = leftGun.AddComponent<TracerLine>();
        effect.rightGun = rightGun.AddComponent<TracerLine>();
        effect.wheels = wheels.ToArray();
        effect.audioSource = audio;
        effect.hitMask = ShotMask();
        return root;
    }

    // =====================================================================
    // Killstreaks (ScriptableObjects)
    // =====================================================================

    static List<KillstreakDefinition> CreateKillstreaks()
    {
        // Startvärden. Används BARA första gången (när filen inte finns).
        // Ändra sedan namn, kills osv. direkt på asset-filerna i Unity.
        EnsureKillstreak("KS_Snitchen", "Ring snitchen", "Snitchen", 3, 15f,
                         "Visar alla fiender på minimapen.", uavPrefab);
        EnsureKillstreak("KS_Grabbarna", "Ring grabbarna", "Grabbarna", 5, 45f,
                         "Tre polare kommer och backar upp dig.", crewPrefab);
        EnsureKillstreak("KS_RS6an", "Ring RS6an", "RS6an", 8, 25f,
                         "Bilen sveper genom gatan och skjuter från sidorna.", carPrefab);
        AssetDatabase.SaveAssets();

        // Hitta ALLA killstreaks i projektet, även nya du har skapat själv.
        List<KillstreakDefinition> all = new List<KillstreakDefinition>();
        foreach (string guid in AssetDatabase.FindAssets("t:KillstreakDefinition"))
        {
            KillstreakDefinition def = AssetDatabase.LoadAssetAtPath<KillstreakDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (def != null) all.Add(def);
        }
        all.Sort((a, b) => a.killsRequired.CompareTo(b.killsRequired));
        return all;
    }

    static void EnsureKillstreak(string file, string displayName, string codeWord, int kills,
                                 float duration, string description, KillstreakEffect prefab)
    {
        string path = $"{KillstreakDir}/{file}.asset";
        KillstreakDefinition def = AssetDatabase.LoadAssetAtPath<KillstreakDefinition>(path);
        if (def == null)
        {
            def = ScriptableObject.CreateInstance<KillstreakDefinition>();
            def.displayName = displayName;
            def.codeWord = codeWord;
            def.killsRequired = kills;
            def.duration = duration;
            def.description = description;
            def.effectPrefab = prefab;
            AssetDatabase.CreateAsset(def, path);
        }
        else if (def.effectPrefab == null)
        {
            def.effectPrefab = prefab;
            EditorUtility.SetDirty(def);
        }
    }

    // =====================================================================
    // Ljus
    // =====================================================================

    static void BuildLighting()
    {
        GameObject sun = new GameObject("Sun");
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = new Color(1f, 0.9f, 0.78f);
        light.shadows = LightShadows.Hard; // hårda skuggor är billigast. Sätt till None om det laggar.
        sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.2f);
        RenderSettings.fog = false;
        RenderSettings.sun = light;
    }

    // =====================================================================
    // Miljön: mark, gator, hus, lampor, skydd
    // =====================================================================

    static NavMeshSurface BuildEnvironment()
    {
        GameObject env = new GameObject("Environment");
        Transform e = env.transform;
        System.Random rng = new System.Random(42); // samma frö = samma stad varje gång

        // Mark (en tjock låda, så att collidern är stabil)
        Prim(PrimitiveType.Cube, "Ground", e, new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f), matGround);

        // Vägar (bara grafik, ingen collider)
        float roadLength = 200f;
        Prim(PrimitiveType.Cube, "Road_NS", e, new Vector3(0f, 0.005f, 0f), new Vector3(RoadHalfWidth * 2f, 0.01f, roadLength), matRoad, false);
        Prim(PrimitiveType.Cube, "Road_EW", e, new Vector3(0f, 0.006f, 0f), new Vector3(roadLength, 0.01f, RoadHalfWidth * 2f), matRoad, false);

        // Trottoarer
        float swCenter = (RoadHalfWidth + BuildingStart) * 0.5f;
        float swWidth = BuildingStart - RoadHalfWidth;
        float swLength = StreetEnd - RoadHalfWidth;
        float swMid = (StreetEnd + RoadHalfWidth) * 0.5f;
        for (int a = -1; a <= 1; a += 2)
        {
            for (int b = -1; b <= 1; b += 2)
            {
                Prim(PrimitiveType.Cube, "Sidewalk", e, new Vector3(a * swCenter, 0.012f, b * swMid), new Vector3(swWidth, 0.02f, swLength), matSidewalk, false);
                Prim(PrimitiveType.Cube, "Sidewalk", e, new Vector3(b * swMid, 0.012f, a * swCenter), new Vector3(swLength, 0.02f, swWidth), matSidewalk, false);
            }
        }

        // Streckade mittlinjer
        for (float p = -95f; p <= 95f; p += 6f)
        {
            if (Mathf.Abs(p) < RoadHalfWidth + 2f) continue; // inte i korsningen
            Prim(PrimitiveType.Cube, "Line", e, new Vector3(0f, 0.015f, p), new Vector3(0.15f, 0.01f, 2.5f), matLine, false);
            Prim(PrimitiveType.Cube, "Line", e, new Vector3(p, 0.016f, 0f), new Vector3(2.5f, 0.01f, 0.15f), matLine, false);
        }

        // Övergångsställen runt korsningen
        for (int s = -1; s <= 1; s += 2)
        {
            for (float o = -4f; o <= 4f; o += 1.2f)
            {
                Prim(PrimitiveType.Cube, "Crosswalk", e, new Vector3(o, 0.017f, s * 6.5f), new Vector3(0.6f, 0.01f, 2.2f), matLine, false);
                Prim(PrimitiveType.Cube, "Crosswalk", e, new Vector3(s * 6.5f, 0.017f, o), new Vector3(2.2f, 0.01f, 0.6f), matLine, false);
            }
        }

        // Husfasader: två rader längs huvudgatan och två längs tvärgatan, i alla fyra kvarter.
        Transform buildings = Empty("Buildings", e, Vector3.zero).transform;
        float rowCenter = BuildingStart + BuildingDepth * 0.5f;
        float crossRowStart = BuildingStart + BuildingDepth;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                // Längs huvudgatan (nord–syd)
                float z = BuildingStart;
                while (z < StreetEnd - 0.1f)
                {
                    float len = Mathf.Min(Range(rng, 8f, 14f), StreetEnd - z);
                    float h = Range(rng, 6f, 16f);
                    Building(buildings, rng, new Vector3(sx * rowCenter, h * 0.5f, sz * (z + len * 0.5f)),
                             new Vector3(BuildingDepth, h, len - 0.4f), new Vector3(-sx, 0f, 0f));
                    z += len;
                }
                // Längs tvärgatan (öst–väst)
                float x = crossRowStart;
                while (x < StreetEnd - 0.1f)
                {
                    float len = Mathf.Min(Range(rng, 8f, 14f), StreetEnd - x);
                    float h = Range(rng, 6f, 16f);
                    Building(buildings, rng, new Vector3(sx * (x + len * 0.5f), h * 0.5f, sz * rowCenter),
                             new Vector3(len - 0.4f, h, BuildingDepth), new Vector3(0f, 0f, -sz));
                    x += len;
                }
            }
        }

        BuildStreetLamps(e);
        BuildCover(e, rng);

        // Osynliga väggar runt kartan (bilen har inga colliders och kör rakt igenom).
        Transform walls = Empty("MapBounds", e, Vector3.zero).transform;
        float wallLength = MapEdge * 2f + 2f;
        foreach (Vector3 dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            GameObject wall = Empty("Wall", walls, dir * MapEdge + Vector3.up * 5f);
            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.size = dir.x != 0f ? new Vector3(1f, 10f, wallLength) : new Vector3(wallLength, 10f, 1f);
        }

        // Statisk = Unity kan slå ihop geometrin och rita den snabbare.
        foreach (Transform t in env.GetComponentsInChildren<Transform>())
        {
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // NavMesh byggs bara från miljön (inte spelare/bots).
        NavMeshSurface surface = env.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        return surface;
    }

    static void Building(Transform parent, System.Random rng, Vector3 center, Vector3 size, Vector3 streetSide)
    {
        Material mat = matBuildings[rng.Next(matBuildings.Length)];
        GameObject b = Prim(PrimitiveType.Cube, "Building", parent, center, size, mat);

        // Ett mörkt skyltfönster mot gatan i bottenvåningen. Ingen collider.
        float facadeLength = streetSide.x != 0f ? size.z : size.x;
        float halfDepth = (streetSide.x != 0f ? size.x : size.z) * 0.5f;
        Vector3 windowPos = new Vector3(center.x, 1.6f, center.z) + streetSide * (halfDepth + 0.03f);
        Vector3 windowSize = streetSide.x != 0f
            ? new Vector3(0.06f, 2.2f, facadeLength * 0.6f)
            : new Vector3(facadeLength * 0.6f, 2.2f, 0.06f);
        Prim(PrimitiveType.Cube, "ShopWindow", parent, windowPos, windowSize, matShopWindow, false);
    }

    static void BuildStreetLamps(Transform env)
    {
        Transform lamps = Empty("StreetLamps", env, Vector3.zero).transform;
        float side = BuildingStart - 0.8f;

        // Lampor utan ljuskälla längs gatorna (bara lysande material = gratis).
        int i = 0;
        foreach (float p in new[] { -60f, -40f, -20f, 20f, 40f, 60f })
        {
            float s = (i++ % 2 == 0) ? 1f : -1f;
            Lamp(lamps, new Vector3(s * side, 0f, p), false);
            Lamp(lamps, new Vector3(p, 0f, -s * side), false);
        }

        // Fyra lampor med riktiga (skuggfria) punktljus runt korsningen.
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Lamp(lamps, new Vector3(sx * side, 0f, sz * side), true);
            }
        }
    }

    static void Lamp(Transform parent, Vector3 position, bool withLight)
    {
        GameObject lamp = Empty("StreetLamp", parent, position);
        Prim(PrimitiveType.Cylinder, "Post", lamp.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.18f, 2.5f, 0.18f), matLampPost);
        Prim(PrimitiveType.Cube, "Head", lamp.transform, new Vector3(0f, 5.1f, 0f), new Vector3(0.5f, 0.25f, 0.5f), matLampHead, false);

        if (withLight)
        {
            GameObject lightGo = Empty("Light", lamp.transform, new Vector3(0f, 4.8f, 0f));
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 14f;
            light.intensity = 3f;
            light.color = new Color(1f, 0.82f, 0.55f);
            light.shadows = LightShadows.None; // inga skuggor = billigt
        }
    }

    static void BuildCover(Transform env, System.Random rng)
    {
        Transform cover = Empty("Cover", env, Vector3.zero).transform;

        // Parkerade bilar längs vägkanten (skydd). Håller sig utanför RS6ans körfält.
        foreach (Vector2 p in new[] { new Vector2(4.2f, -55f), new Vector2(-4.2f, -30f), new Vector2(4.2f, 25f), new Vector2(-4.2f, 48f) })
        {
            ParkedCar(cover, rng, new Vector3(p.x, 0f, p.y), false);
        }
        foreach (Vector2 p in new[] { new Vector2(-50f, 4.2f), new Vector2(-28f, -4.2f), new Vector2(30f, 4.2f), new Vector2(52f, -4.2f) })
        {
            ParkedCar(cover, rng, new Vector3(p.x, 0f, p.y), true);
        }

        // Betongblock
        Prim(PrimitiveType.Cube, "Barrier", cover, new Vector3(-2.5f, 0.45f, 18f), new Vector3(3f, 0.9f, 0.6f), matBarrier);
        Prim(PrimitiveType.Cube, "Barrier", cover, new Vector3(2.5f, 0.45f, 32f), new Vector3(3f, 0.9f, 0.6f), matBarrier);
        Prim(PrimitiveType.Cube, "Barrier", cover, new Vector3(-18f, 0.45f, 2.5f), new Vector3(0.6f, 0.9f, 3f), matBarrier);
        Prim(PrimitiveType.Cube, "Barrier", cover, new Vector3(-34f, 0.45f, -2.5f), new Vector3(0.6f, 0.9f, 3f), matBarrier);

        // Lådor på trottoaren
        Prim(PrimitiveType.Cube, "Crate", cover, new Vector3(-6.5f, 0.6f, 11f), Vector3.one * 1.2f, matCrate);
        Prim(PrimitiveType.Cube, "Crate", cover, new Vector3(11f, 0.6f, 6.5f), Vector3.one * 1.2f, matCrate);
        Prim(PrimitiveType.Cube, "Crate", cover, new Vector3(6.5f, 0.6f, -24f), Vector3.one * 1.2f, matCrate);
    }

    static void ParkedCar(Transform parent, System.Random rng, Vector3 position, bool alongX)
    {
        GameObject car = Empty("ParkedCar", parent, position);
        if (alongX) car.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        Material mat = matParkedCars[rng.Next(matParkedCars.Length)];
        Prim(PrimitiveType.Cube, "Body", car.transform, new Vector3(0f, 0.6f, 0f), new Vector3(1.8f, 0.9f, 4.2f), mat);
        Prim(PrimitiveType.Cube, "Cabin", car.transform, new Vector3(0f, 1.3f, -0.2f), new Vector3(1.6f, 0.55f, 2.2f), matCarGlass);
    }

    // =====================================================================
    // Punkter: spawn, patrull, bilrutt
    // =====================================================================

    class Points
    {
        public Transform[] playerSpawns, enemySpawns, allySpawns, patrol, carRoute;
    }

    static Points BuildPoints()
    {
        Transform root = new GameObject("Points").transform;
        Points pts = new Points();

        pts.playerSpawns = MakePoints(root, "PlayerSpawns", new[]
        {
            new Vector3(0f, 0f, -55f), new Vector3(-3f, 0f, -40f), new Vector3(3f, 0f, -25f),
            new Vector3(-50f, 0f, 3f), new Vector3(50f, 0f, -3f), new Vector3(0f, 0f, 55f),
        }, Vector3.zero);

        pts.enemySpawns = MakePoints(root, "EnemySpawns", new[]
        {
            new Vector3(0f, 0f, 62f), new Vector3(-3f, 0f, 45f), new Vector3(62f, 0f, 0f),
            new Vector3(45f, 0f, 3f), new Vector3(-62f, 0f, 0f), new Vector3(-45f, 0f, -3f),
        }, Vector3.zero);

        // Grabbarna kommer från gatornas ändar = kartans kant.
        pts.allySpawns = MakePoints(root, "AllySpawns", new[]
        {
            new Vector3(0f, 0f, -68f), new Vector3(0f, 0f, 68f), new Vector3(-68f, 0f, 0f), new Vector3(68f, 0f, 0f),
        }, Vector3.zero);

        List<Vector3> patrol = new List<Vector3> { Vector3.zero };
        foreach (float d in new[] { 15f, 35f, 55f })
        {
            patrol.Add(new Vector3(0f, 0f, d));
            patrol.Add(new Vector3(0f, 0f, -d));
            patrol.Add(new Vector3(d, 0f, 0f));
            patrol.Add(new Vector3(-d, 0f, 0f));
        }
        pts.patrol = MakePoints(root, "PatrolPoints", patrol.ToArray(), Vector3.zero);

        // Bilens rutt: in från söder i högra körfältet, höger i korsningen, ut österut.
        pts.carRoute = MakePoints(root, "CarRoute", new[]
        {
            new Vector3(2f, 0f, -95f), new Vector3(2f, 0f, -10f), new Vector3(3.2f, 0f, -4.5f),
            new Vector3(8f, 0f, -2f), new Vector3(95f, 0f, -2f),
        }, Vector3.zero);

        return pts;
    }

    static Transform[] MakePoints(Transform root, string groupName, Vector3[] positions, Vector3 lookAt)
    {
        Transform group = Empty(groupName, root, Vector3.zero).transform;
        Transform[] result = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            Transform t = Empty($"{groupName}_{i}", group, positions[i]).transform;
            Vector3 look = lookAt - positions[i];
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(look);
            result[i] = t;
        }
        return result;
    }

    // =====================================================================
    // Spelaren
    // =====================================================================

    static GameObject FindPlayerArmaturePrefab()
    {
        GameObject fallback = null;
        foreach (string guid in AssetDatabase.FindAssets("PlayerArmature t:Prefab"))
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go == null || go.GetComponent<ThirdPersonController>() == null) continue;
            if (go.name == "PlayerArmature") return go;
            if (fallback == null) fallback = go;
        }
        return fallback;
    }

    static GameObject BuildPlayer(GameObject prefab, Transform spawn)
    {
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.name = "Player";
        player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

        ThirdPersonController tpc = player.GetComponent<ThirdPersonController>();
        tpc.GroundLayers = 1 << 0; // marken ligger på Default
        Transform cameraRoot = tpc.CinemachineCameraTarget != null
            ? tpc.CinemachineCameraTarget.transform
            : player.transform;

        // Lager: själva spelaren på "Player", all grafik på "PlayerBody" (göms i förstaperson).
        player.layer = Layer(LayerPlayer);
        foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
        {
            r.gameObject.layer = Layer(LayerPlayerBody);
        }

        // Punkt för förstapersonskameran, ungefär vid ögonen.
        Empty("FirstPersonCameraPoint", cameraRoot, new Vector3(0f, 0.25f, 0.15f));

        // Placeholder-vapen i tredjeperson (följer siktet).
        GameObject tpsGun = Prim(PrimitiveType.Cube, "ThirdPersonGun", cameraRoot, new Vector3(0.32f, -0.2f, 0.45f),
                                 new Vector3(0.1f, 0.14f, 0.55f), matGun, false);
        tpsGun.layer = Layer(LayerPlayerBody);
        GameObject tpsMuzzle = Empty("ThirdPersonMuzzle", cameraRoot, new Vector3(0.32f, -0.17f, 0.75f));

        GameObject tracerGo = Empty("Tracer", player.transform, Vector3.zero);
        tracerGo.AddComponent<LineRenderer>();
        TracerLine tracer = tracerGo.AddComponent<TracerLine>();

        TeamMember member = player.AddComponent<TeamMember>();
        member.team = Team.Player;
        member.displayName = "Du";
        member.isLocalPlayer = true;
        member.aimHeight = 1.3f;

        Health health = player.AddComponent<Health>();
        health.maxHealth = 100f;
        health.regenDelay = 4f;
        health.regenPerSecond = 20f;

        // CharacterController är spelarens collider, så hitboxen sitter på roten.
        Hitbox hitbox = player.AddComponent<Hitbox>();
        hitbox.owner = health;

        AudioSource audio = player.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;

        PlayerShooter shooter = player.AddComponent<PlayerShooter>();
        shooter.thirdPersonMuzzle = tpsMuzzle.transform;
        shooter.tracer = tracer;
        shooter.audioSource = audio;
        shooter.hitMask = ShotMask();

        player.AddComponent<PlayerLife>();
        CameraModeController modes = player.AddComponent<CameraModeController>();
        modes.shooter = shooter;
        shooter.cameraModes = modes;

        return player;
    }

    // =====================================================================
    // Kameror (Cinemachine 3)
    // =====================================================================

    class CameraRig
    {
        public Camera main;
        public Camera minimap;
    }

    static CameraRig BuildCameras(GameObject player)
    {
        CameraRig rig = new CameraRig();
        ThirdPersonController tpc = player.GetComponent<ThirdPersonController>();
        Transform cameraRoot = tpc.CinemachineCameraTarget != null ? tpc.CinemachineCameraTarget.transform : player.transform;
        Transform fpsPoint = cameraRoot.Find("FirstPersonCameraPoint");
        CameraModeController modes = player.GetComponent<CameraModeController>();
        PlayerShooter shooter = player.GetComponent<PlayerShooter>();

        // --- Huvudkameran med CinemachineBrain ---
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 300f;
        cam.cullingMask = ~(1 << Layer(LayerMinimap)); // huvudkameran ser inte minimap-prickar
        camGo.AddComponent<AudioListener>();
        CinemachineBrain brain = camGo.AddComponent<CinemachineBrain>();
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.2f);
        UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = false;
        camData.antialiasing = AntialiasingMode.None;
        rig.main = cam;

        // --- Viewmodel: vapnet i förstaperson, sitter på kameran ---
        Transform vm = Empty("Viewmodel", camGo.transform, modes.hipPosition).transform;
        Prim(PrimitiveType.Cube, "Receiver", vm, Vector3.zero, new Vector3(0.07f, 0.1f, 0.32f), matGun, false);
        Prim(PrimitiveType.Cube, "Barrel", vm, new Vector3(0f, 0.015f, 0.27f), new Vector3(0.03f, 0.03f, 0.25f), matGun, false);
        Prim(PrimitiveType.Cube, "Magazine", vm, new Vector3(0f, -0.1f, 0.05f), new Vector3(0.05f, 0.14f, 0.07f), matGun, false);
        Prim(PrimitiveType.Cube, "Stock", vm, new Vector3(0f, -0.02f, -0.22f), new Vector3(0.05f, 0.08f, 0.16f), matGun, false);
        Prim(PrimitiveType.Cube, "RearSight", vm, new Vector3(0f, 0.065f, -0.08f), new Vector3(0.03f, 0.03f, 0.02f), matGun, false);
        Prim(PrimitiveType.Cube, "FrontSight", vm, new Vector3(0f, 0.062f, 0.2f), new Vector3(0.008f, 0.025f, 0.008f), matBlipEnemy, false);
        GameObject fpsMuzzle = Empty("Muzzle", vm, new Vector3(0f, 0.015f, 0.42f));
        SetLayerRecursive(vm.gameObject, Layer(LayerViewmodel));
        NoShadows(vm.gameObject);
        vm.gameObject.SetActive(false);

        // --- Tredjepersonskamera ---
        GameObject tpsGo = new GameObject("TPS Camera");
        CinemachineCamera tps = tpsGo.AddComponent<CinemachineCamera>();
        tps.Follow = cameraRoot;
        tps.Lens.FieldOfView = modes.thirdPersonFov;
        tps.Lens.NearClipPlane = 0.05f;
        tps.Lens.FarClipPlane = 300f;
        CinemachineThirdPersonFollow follow = tpsGo.AddComponent<CinemachineThirdPersonFollow>();
        follow.ShoulderOffset = new Vector3(0.9f, 0.1f, 0f);
        follow.VerticalArmLength = 0.3f;
        follow.CameraSide = 1f;
        follow.CameraDistance = modes.thirdPersonDistance;
        follow.Damping = new Vector3(0.1f, 0.25f, 0.3f);
        // Kamerakollision (så att kameran inte går in i husen). Sätts via SerializedObject för säkerhets skull.
        SetSerialized(follow, "AvoidObstacles.Enabled", true);
        SetSerialized(follow, "AvoidObstacles.CameraRadius", 0.2f);
        SetSerialized(follow, "AvoidObstacles.IgnoreTag", "Player");
        SetSerializedMask(follow, "AvoidObstacles.CollisionFilter", 1 << 0);

        // --- Förstapersonskamera ---
        GameObject fpsGo = new GameObject("FPS Camera");
        CinemachineCamera fps = fpsGo.AddComponent<CinemachineCamera>();
        fps.Follow = fpsPoint != null ? fpsPoint : cameraRoot;
        fps.Lens.FieldOfView = modes.firstPersonFov;
        fps.Lens.NearClipPlane = 0.03f;
        fps.Lens.FarClipPlane = 300f;
        fpsGo.AddComponent<CinemachineHardLockToTarget>();
        fpsGo.AddComponent<CinemachineRotateWithFollowTarget>();
        fpsGo.SetActive(false);

        modes.thirdPersonCamera = tps;
        modes.firstPersonCamera = fps;
        modes.mainCamera = cam;
        modes.viewmodel = vm;
        shooter.firstPersonMuzzle = fpsMuzzle.transform;

        // --- Minimap-kamera ---
        GameObject mmGo = new GameObject("Minimap Camera");
        Camera mm = mmGo.AddComponent<Camera>();
        mm.orthographic = true;
        mm.clearFlags = CameraClearFlags.SolidColor;
        mm.backgroundColor = new Color(0.1f, 0.12f, 0.1f);
        mm.cullingMask = (1 << 0) | (1 << Layer(LayerMinimap)); // miljö + prickar (inte bots eller spelare)
        mm.depth = -10f;
        mm.nearClipPlane = 0.3f;
        mm.farClipPlane = 120f;
        mm.allowHDR = false;
        mm.allowMSAA = false;
        UniversalAdditionalCameraData mmData = mm.GetUniversalAdditionalCameraData();
        mmData.renderShadows = false;
        mmData.renderPostProcessing = false;
        MinimapController mmc = mmGo.AddComponent<MinimapController>();
        mmc.player = player.transform;
        rig.minimap = mm;

        return rig;
    }

    static void SetSerialized(Object target, string path, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(path);
        if (p == null)
        {
            Debug.LogWarning($"Hittade inte {path} på {target.GetType().Name} (annan Cinemachine-version?). Ställ in manuellt.");
            return;
        }
        switch (value)
        {
            case bool b: p.boolValue = b; break;
            case float f: p.floatValue = f; break;
            case string s: p.stringValue = s; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetSerializedMask(Object target, string path, int mask)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(path);
        if (p == null) return;
        p.intValue = mask;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // =====================================================================
    // Managers: GameRefs, killstreaks, poäng, fiender, events
    // =====================================================================

    static GameObject BuildManagers(GameObject player, Points points, List<KillstreakDefinition> killstreaks)
    {
        GameObject game = new GameObject("_Game");

        GameRefs refs = game.AddComponent<GameRefs>();
        refs.player = player.GetComponent<TeamMember>();
        refs.playerSpawnPoints = points.playerSpawns;
        refs.allySpawnPoints = points.allySpawns;
        refs.carRoute = points.carRoute;

        KillstreakManager ksm = game.AddComponent<KillstreakManager>();
        ksm.killstreaks = new List<KillstreakDefinition>(killstreaks);

        KillstreakActivator activator = game.AddComponent<KillstreakActivator>();
        AudioSource audio = game.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        activator.audioSource = audio;

        TeamScoreManager score = game.AddComponent<TeamScoreManager>();
        score.scoreToWin = 30;

        EnemySpawner spawner = game.AddComponent<EnemySpawner>();
        spawner.enemyPrefab = enemyPrefab;
        spawner.enemyCount = 5;
        spawner.spawnPoints = points.enemySpawns;
        spawner.patrolPoints = points.patrol;

        // Externa events (förberett för streamer-integration)
        GameObject events = Empty("ExternalEvents", game.transform, Vector3.zero);
        EventRouter router = events.AddComponent<EventRouter>();
        float[] amounts = { 20f, 50f, 100f };
        for (int i = 0; i < killstreaks.Count && i < amounts.Length; i++)
        {
            router.rules.Add(new EventRouter.EventRule { eventType = "donation", minAmount = amounts[i], killstreak = killstreaks[i] });
        }
        events.AddComponent<DebugEventSource>();

        return game;
    }

    // =====================================================================
    // HUD och mobil (uGUI)
    // =====================================================================

    static void BuildHud(GameObject player, CameraRig rig)
    {
        // EventSystem behövs för att kunna klicka på knappar (med nya Input System).
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject canvasGo = new GameObject("HUD", typeof(RectTransform));
        canvasGo.layer = 5;
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform c = canvasGo.transform;

        Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f), topCenter = new Vector2(0.5f, 1f);
        Vector2 bottomRight = new Vector2(1f, 0f), bottomCenter = new Vector2(0.5f, 0f);
        Vector2 center = new Vector2(0.5f, 0.5f);
        Color panelColor = new Color(0f, 0f, 0f, 0.45f);

        // --- Minimap uppe till vänster ---
        Image mmFrame = UiFactory.CreateImage("Minimap", c, new Color(0f, 0f, 0f, 0.6f));
        UiFactory.Place(mmFrame.rectTransform, topLeft, topLeft, new Vector2(20f, -20f), new Vector2(240f, 240f));
        RawImage mmImage = UiFactory.CreateRect("MinimapImage", mmFrame.transform).gameObject.AddComponent<RawImage>();
        UiFactory.Stretch(mmImage.rectTransform, 4f);
        mmImage.raycastTarget = false;
        Image marker = UiFactory.CreateImage("PlayerMarker", mmFrame.transform, new Color(1f, 0.9f, 0.2f));
        UiFactory.Place(marker.rectTransform, center, center, Vector2.zero, new Vector2(12f, 12f));
        marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Text uavLabel = UiFactory.CreateText("UavLabel", mmFrame.transform, "UAV", 18, TextAnchor.UpperLeft, new Color(1f, 0.3f, 0.3f), FontStyle.Bold);
        UiFactory.Place(uavLabel.rectTransform, topLeft, topLeft, new Vector2(10f, -8f), new Vector2(160f, 24f));
        uavLabel.enabled = false;

        MinimapController mmc = rig.minimap.GetComponent<MinimapController>();
        mmc.targetImage = mmImage;
        mmc.uavLabel = uavLabel;

        // --- Killfeed uppe till höger ---
        RectTransform feed = UiFactory.CreateRect("Killfeed", c);
        UiFactory.Place(feed, topRight, topRight, new Vector2(-20f, -20f), new Vector2(560f, 260f));
        VerticalLayoutGroup feedLayout = feed.gameObject.AddComponent<VerticalLayoutGroup>();
        feedLayout.childAlignment = TextAnchor.UpperRight;
        feedLayout.childControlHeight = true;
        feedLayout.childControlWidth = true;
        feedLayout.childForceExpandHeight = false;
        feedLayout.childForceExpandWidth = true;
        feedLayout.spacing = 4f;
        Killfeed killfeed = canvasGo.AddComponent<Killfeed>();
        killfeed.container = feed;

        // --- Lagpoäng högst upp ---
        Image scoreBg = UiFactory.CreateImage("Score", c, panelColor);
        UiFactory.Place(scoreBg.rectTransform, topCenter, topCenter, new Vector2(0f, -12f), new Vector2(580f, 72f));
        Text scoreText = UiFactory.CreateText("ScoreText", scoreBg.transform, "", 30, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);
        UiFactory.Place(scoreText.rectTransform, topCenter, topCenter, new Vector2(0f, -6f), new Vector2(580f, 40f));
        Text goalText = UiFactory.CreateText("GoalText", scoreBg.transform, "", 16, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.7f));
        UiFactory.Place(goalText.rectTransform, bottomCenter, bottomCenter, new Vector2(0f, 6f), new Vector2(580f, 22f));

        // --- Ammo och hälsa nere till höger ---
        Image ammoPanel = UiFactory.CreateImage("AmmoHealth", c, panelColor);
        UiFactory.Place(ammoPanel.rectTransform, bottomRight, bottomRight, new Vector2(-20f, 20f), new Vector2(320f, 110f));
        Text ammoText = UiFactory.CreateText("Ammo", ammoPanel.transform, "30 / 150", 44, TextAnchor.UpperRight, Color.white, FontStyle.Bold);
        UiFactory.Place(ammoText.rectTransform, topRight, topRight, new Vector2(-12f, -4f), new Vector2(300f, 54f));
        Image healthBg = UiFactory.CreateImage("HealthBar", ammoPanel.transform, new Color(0.15f, 0.15f, 0.15f, 0.9f));
        UiFactory.Place(healthBg.rectTransform, bottomRight, bottomRight, new Vector2(-62f, 18f), new Vector2(236f, 14f));
        Image healthFill = UiFactory.CreateImage("Fill", healthBg.transform, new Color(0.3f, 0.9f, 0.4f));
        UiFactory.Stretch(healthFill.rectTransform);
        healthFill.rectTransform.pivot = new Vector2(0f, 0.5f); // skalas från vänster
        Text healthText = UiFactory.CreateText("HealthText", ammoPanel.transform, "100", 22, TextAnchor.MiddleRight, Color.white, FontStyle.Bold);
        UiFactory.Place(healthText.rectTransform, bottomRight, bottomRight, new Vector2(-12f, 10f), new Vector2(46f, 30f));

        Text streakText = UiFactory.CreateText("StreakText", c, "", 15, TextAnchor.LowerRight, new Color(1f, 1f, 1f, 0.8f), FontStyle.Bold);
        UiFactory.Place(streakText.rectTransform, bottomRight, bottomRight, new Vector2(-20f, 136f), new Vector2(700f, 22f));

        // --- Hårkors i mitten ---
        RectTransform crosshair = UiFactory.CreateRect("Crosshair", c);
        UiFactory.Place(crosshair, center, center, Vector2.zero, Vector2.zero);
        RectTransform[] bars = new RectTransform[4];
        Vector2[] sizes = { new Vector2(2f, 10f), new Vector2(2f, 10f), new Vector2(10f, 2f), new Vector2(10f, 2f) };
        string[] names = { "Up", "Down", "Left", "Right" };
        for (int i = 0; i < 4; i++)
        {
            Image bar = UiFactory.CreateImage("Bar_" + names[i], crosshair, Color.white);
            bars[i] = UiFactory.Place(bar.rectTransform, center, center, Vector2.zero, sizes[i]);
        }

        // --- Popups och mittmeddelande ---
        RectTransform popups = UiFactory.CreateRect("Popups", c);
        UiFactory.Place(popups, center, center, new Vector2(0f, -90f), new Vector2(600f, 200f));
        HitPopup popup = canvasGo.AddComponent<HitPopup>();
        popup.container = popups;

        Text centerText = UiFactory.CreateText("CenterMessage", c, "", 56, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UiFactory.Place(centerText.rectTransform, center, center, new Vector2(0f, 150f), new Vector2(900f, 200f));

        HudController hud = canvasGo.AddComponent<HudController>();
        hud.shooter = player.GetComponent<PlayerShooter>();
        hud.playerHealth = player.GetComponent<Health>();
        hud.playerLife = player.GetComponent<PlayerLife>();
        hud.cameraModes = player.GetComponent<CameraModeController>();
        hud.ammoText = ammoText;
        hud.healthText = healthText;
        hud.healthFill = healthFill.rectTransform;
        hud.healthFillImage = healthFill;
        hud.streakText = streakText;
        hud.scoreText = scoreText;
        hud.scoreGoalText = goalText;
        hud.centerText = centerText;
        hud.crosshairBars = bars;

        BuildPhone(c, player);
    }

    static void BuildPhone(Transform canvas, GameObject player)
    {
        Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f), center = new Vector2(0.5f, 0.5f);
        Vector2 bottomRight = new Vector2(1f, 0f), bottomCenter = new Vector2(0.5f, 0f);

        Image phone = UiFactory.CreateImage("Phone", canvas, new Color(0.05f, 0.05f, 0.07f, 0.97f));
        UiFactory.Place(phone.rectTransform, bottomRight, bottomRight, new Vector2(-20f, -520f), new Vector2(290f, 450f));

        Image screen = UiFactory.CreateImage("Screen", phone.transform, new Color(0.11f, 0.12f, 0.15f, 1f));
        UiFactory.Stretch(screen.rectTransform, 8f);
        Transform s = screen.transform;

        Text brand = UiFactory.CreateText("Brand", s, "EkiPhone", 16, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.5f), FontStyle.Bold);
        UiFactory.Place(brand.rectTransform, topLeft, topLeft, new Vector2(12f, -8f), new Vector2(140f, 22f));
        Text status = UiFactory.CreateText("Status", s, "Streak: 0", 16, TextAnchor.UpperRight, new Color(1f, 0.85f, 0.3f), FontStyle.Bold);
        UiFactory.Place(status.rectTransform, topRight, topRight, new Vector2(-12f, -8f), new Vector2(140f, 22f));
        Text title = UiFactory.CreateText("Title", s, "Kontakter", 26, TextAnchor.UpperLeft, Color.white, FontStyle.Bold);
        UiFactory.Place(title.rectTransform, topLeft, topLeft, new Vector2(12f, -32f), new Vector2(250f, 34f));

        RectTransform list = UiFactory.CreateRect("Contacts", s);
        list.anchorMin = Vector2.zero;
        list.anchorMax = Vector2.one;
        list.offsetMin = new Vector2(10f, 40f);
        list.offsetMax = new Vector2(-10f, -74f);
        VerticalLayoutGroup layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        Text footer = UiFactory.CreateText("Footer", s, "Klicka för att ringa  •  [TAB] stäng", 13, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.5f));
        UiFactory.Place(footer.rectTransform, bottomCenter, bottomCenter, new Vector2(0f, 10f), new Vector2(260f, 22f));

        // "Ringer..."-skärmen
        Image calling = UiFactory.CreateImage("CallingPanel", s, new Color(0.05f, 0.22f, 0.12f, 0.98f));
        UiFactory.Stretch(calling.rectTransform);
        Text callingTitle = UiFactory.CreateText("CallingTitle", calling.transform, "Ringer...", 26, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UiFactory.Place(callingTitle.rectTransform, center, center, new Vector2(0f, 20f), new Vector2(260f, 40f));
        Text callingSub = UiFactory.CreateText("CallingSubtitle", calling.transform, "", 16, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
        UiFactory.Place(callingSub.rectTransform, center, center, new Vector2(0f, -20f), new Vector2(260f, 30f));
        calling.gameObject.SetActive(false);

        AudioSource audio = phone.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = false;

        PhoneUI ui = phone.gameObject.AddComponent<PhoneUI>();
        ui.phoneRoot = phone.rectTransform;
        ui.contactList = list;
        ui.callingPanel = calling.gameObject;
        ui.callingTitle = callingTitle;
        ui.callingSubtitle = callingSub;
        ui.statusText = status;
        ui.audioSource = audio;
        ui.playerController = player.GetComponent<ThirdPersonController>();
    }

    // =====================================================================
    // NavMesh och Build Settings
    // =====================================================================

    static void BakeNavMesh(NavMeshSurface surface)
    {
        surface.BuildNavMesh();
        if (surface.navMeshData == null)
        {
            Debug.LogError("NavMesh kunde inte bakas. Markera Environment och tryck Bake på NavMeshSurface.");
            return;
        }

        // Spara NavMesh-datat som en fil så att den finns kvar när scenen öppnas igen.
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath) != null) AssetDatabase.DeleteAsset(NavMeshPath);
        AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        EditorUtility.SetDirty(surface);
        AssetDatabase.SaveAssets();
    }

    static void AddSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(sc => sc.path == ScenePath))
        {
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
