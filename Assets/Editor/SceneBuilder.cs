#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Editor tool that assembles the scene "ForestCamp" from our assets.
/// Menu:  Forest Camp → 1. Build Scene   and   Forest Camp → 2. Bake Lighting
///
/// This is only a helper for placing objects (like doing it by hand in the editor,
/// but repeatable). All the graphics and gameplay logic is in Assets/Scripts and
/// Assets/Shaders.
/// </summary>
public static class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/ForestCamp.unity";
    const string Tex = "Assets/Art/Textures/";
    const string Models = "Assets/Art/Models/";
    const string Audio = "Assets/Art/Audio/";
    const string Mats = "Assets/Art/Materials/";
    const string Prefabs = "Assets/Prefabs/";
    const string Anims = "Assets/Animations/";
    const string Jolleen = "Assets/Character/Jolleen/";

    static TerrainGenerator terrain;
    static System.Random random;

    // =====================================================================
    [MenuItem("Forest Camp/1. Build Scene")]
    public static void BuildScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        random = new System.Random(2026);

        CreateFolders();
        ConfigureImporters();
        ConfigureProject();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- materials ----------
        Material ground = LitMaterial("Ground", Color.white, Tex + "Ground_Albedo.png", Tex + "Ground_Normal.png", 0.15f);
        Material stone = LitMaterial("Stone", Color.white, Tex + "Stone_Albedo.png", Tex + "Stone_Normal.png", 0.5f,
                                     Tex + "Stone_MetallicSmoothness.png");
        Material planks = LitMaterial("Planks", Color.white, Tex + "Planks_Albedo.png", Tex + "Planks_Normal.png", 0.25f);
        Material bark = BarkMaterial();
        Material wood = LitMaterial("Wood", new Color(0.45f, 0.3f, 0.18f), null, null, 0.2f);
        Material metal = LitMaterial("DarkMetal", new Color(0.12f, 0.12f, 0.13f), null, null, 0.6f, null, 0.8f);
        Material lanternGlass = EmissiveMaterial("LanternGlass", new Color(1f, 0.75f, 0.4f), 3f);
        Material firewoodGlow = EmissiveMaterial("FirewoodGlow", new Color(1f, 0.55f, 0.2f), 0.6f, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "ProceduralBark.png"));
        Material embers = EmissiveMaterial("Embers", new Color(1f, 0.3f, 0.05f), 1.5f);
        Material tentFabric = TentMaterial();
        Material water = WaterMaterial();
        Material leaves = FoliageMaterial("Leaves", new Color(0.08f, 0.22f, 0.1f), new Color(0.25f, 0.5f, 0.22f), 0.12f, 4.5f, false);
        Material grass = FoliageMaterial("Grass", new Color(0.18f, 0.35f, 0.12f), new Color(0.55f, 0.75f, 0.3f), 0.06f, 1f, true);
        Material birdMat = LitMaterial("Bird", new Color(0.18f, 0.2f, 0.28f), null, null, 0.3f);
        Material beak = LitMaterial("Beak", new Color(0.95f, 0.6f, 0.1f), null, null, 0.3f);
        Material pineconeMat = LitMaterial("Pinecone", new Color(0.38f, 0.24f, 0.12f), null, null, 0.2f);
        Material sky = SkyMaterial();
        Material additive = ParticleMaterial("Particles_Additive", true);
        Material alphaBlend = ParticleMaterial("Particles_Smoke", false);

        // ---------- prefabs ----------
        ParticleSystem sparklePrefab = CreateSparklePrefab(additive);
        Rigidbody pineconePrefab = CreatePineconePrefab(pineconeMat);

        // ---------- environment ----------
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.72f, 0.76f, 0.78f);

        Light sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.intensity = 1.3f;
        sun.lightmapBakeType = LightmapBakeType.Realtime;   // it moves, so it cannot be baked
        // Shadow bias tuned by testing: lower values gave shadow acne (stripes) on the terrain,
        // higher values made the shadows detach from the tent and rocks (Peter Panning).
        sun.shadowBias = 0.03f;
        sun.shadowNormalBias = 0.3f;
        sun.transform.rotation = Quaternion.Euler(35f, 250f, 0f);
        RenderSettings.sun = sun;

        GameObject world = new GameObject("World");
        GameObject terrainGo = BuildTerrain(world.transform, ground);
        BuildWater(world.transform, water);
        BuildForest(world.transform, bark, leaves, grass, stone);

        // ---------- camp ----------
        GameObject camp = new GameObject("Camp");
        Campfire campfire = BuildCampfire(camp.transform, stone, bark, embers, additive, alphaBlend);
        BuildTent(camp.transform, tentFabric, wood, metal, lanternGlass);
        BuildSupplyCrate(camp.transform, planks, metal, sparklePrefab);
        BuildBenches(camp.transform, bark);
        BuildPushableCrates(camp.transform, planks);
        BuildWaterWheel(world.transform, wood);
        BuildBird(world.transform, birdMat, beak);
        BuildFirewood(world.transform, firewoodGlow, sparklePrefab, additive);
        ParticleSystem fireflies = BuildFireflies(world.transform, additive);

        // ---------- lighting helpers ----------
        BuildProbes(world.transform);
        Volume volume = BuildPostProcessing();

        // ---------- player + camera ----------
        PlayerController player = BuildPlayer();
        Camera cam = BuildCamera(player, pineconePrefab);
        player.cameraTransform = cam.transform;

        // ---------- managers + UI ----------
        AudioManager audio = BuildAudio();
        DayNightCycle dayNight = BuildDayNight(sun, volume, fireflies);
        GameManager gm = BuildUI();
        gm.player = player;
        gm.dayNight = dayNight;
        gm.campfire = campfire;

        // Make sure every material change is written to disk.
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Materials" }))
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[Forest Camp] Scene built. Next: Forest Camp → 2. Bake Lighting.");
    }

    // =====================================================================
    [MenuItem("Forest Camp/2. Bake Lighting")]
    public static void BakeLighting()
    {
        var settings = new LightingSettings { name = "ForestLighting" };
        settings.bakedGI = true;
        settings.realtimeGI = false;
        settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        settings.lightmapResolution = 2f;        // texels per metre (low = fast bake, soft result)
        settings.lightmapMaxSize = 1024;
        settings.directSampleCount = 16;
        settings.indirectSampleCount = 64;
        settings.environmentSampleCount = 64;
        settings.maxBounces = 2;

        string path = "Assets/Scenes/ForestLighting.lighting";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(settings, path);
        Lightmapping.lightingSettings = settings;

        Lightmapping.bakeCompleted -= OnBakeCompleted;
        Lightmapping.bakeCompleted += OnBakeCompleted;
        Lightmapping.BakeAsync();
        Debug.Log("[Forest Camp] Baking lightmaps, light probes and the reflection probe...");
    }

    static void OnBakeCompleted()
    {
        Lightmapping.bakeCompleted -= OnBakeCompleted;

        // OCCLUSION CULLING: objects hidden behind static occluders (trees, rocks, tent) are not drawn.
        StaticOcclusionCulling.smallestOccluder = 2f;
        StaticOcclusionCulling.smallestHole = 0.25f;
        StaticOcclusionCulling.Compute();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[Forest Camp] Lighting and occlusion culling baked, scene saved.");
    }

    // =====================================================================
    // WORLD
    // =====================================================================

    static GameObject BuildTerrain(Transform parent, Material mat)
    {
        GameObject go = new GameObject("Terrain (procedural mesh)");
        go.transform.SetParent(parent);
        go.AddComponent<MeshFilter>();
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<MeshCollider>();
        terrain = go.AddComponent<TerrainGenerator>();
        Mesh mesh = terrain.Generate();
        SaveAsset(mesh, "Assets/Art/Meshes/ProceduralTerrain.asset");
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshCollider>().sharedMesh = mesh;
        MakeStatic(go);
        return go;
    }

    static float Ground(float x, float z) => terrain.HeightAt(x, z);

    static void BuildWater(Transform parent, Material mat)
    {
        GameObject pond = GameObject.CreatePrimitive(PrimitiveType.Plane);
        pond.name = "Pond (water shader)";
        pond.transform.SetParent(parent);
        Object.DestroyImmediate(pond.GetComponent<Collider>());
        pond.transform.position = new Vector3(terrain.pondCenter.x, -0.45f, terrain.pondCenter.y);
        pond.transform.localScale = Vector3.one * 2.2f;
        Renderer r = pond.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static void BuildForest(Transform parent, Material bark, Material leaves, Material grass, Material stone)
    {
        GameObject treeModel = Load<GameObject>(Models + "PineTree.fbx");
        GameObject rockModel = Load<GameObject>(Models + "Rock.fbx");
        GameObject grassModel = Load<GameObject>(Models + "GrassTuft.fbx");

        Transform trees = new GameObject("Trees").transform; trees.SetParent(parent);
        int placed = 0;
        for (int tries = 0; placed < 150 && tries < 3000; tries++)
        {
            Vector2 p = RandomPoint(19f, 66f);
            if (Vector2.Distance(p, terrain.pondCenter) < terrain.pondRadius + 3f) continue;
            GameObject tree = Place(treeModel, trees, p, Rand(1.3f, 2.6f));
            tree.GetComponent<Renderer>().sharedMaterials = new[] { bark, leaves };
            // Trees never move (only their vertices sway in the shader) -> they can take part in occlusion culling.
            GameObjectUtility.SetStaticEditorFlags(tree, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            placed++;
        }

        Transform rocks = new GameObject("Rocks").transform; rocks.SetParent(parent);
        for (int i = 0; i < 40; i++)
        {
            Vector2 p = RandomPoint(9f, 60f);
            GameObject rock = Place(rockModel, rocks, p, Rand(0.6f, 2.2f));
            rock.GetComponent<Renderer>().sharedMaterial = stone;
            rock.AddComponent<MeshCollider>();
            MakeStatic(rock);
        }

        Transform tufts = new GameObject("Grass").transform; tufts.SetParent(parent);
        for (int i = 0; i < 600; i++)
        {
            Vector2 p = RandomPoint(3.5f, 40f);
            if (Vector2.Distance(p, terrain.pondCenter) < terrain.pondRadius - 1f) continue;
            GameObject g = Place(grassModel, tufts, p, Rand(0.8f, 1.6f));
            Renderer r = g.GetComponent<Renderer>();
            r.sharedMaterial = grass;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static Campfire BuildCampfire(Transform parent, Material stone, Material bark, Material embers,
                                  Material additive, Material smokeMat)
    {
        GameObject fire = new GameObject("Campfire");
        fire.transform.SetParent(parent);
        GameObject rockModel = Load<GameObject>(Models + "Rock.fbx");

        for (int i = 0; i < 9; i++)   // ring of stones
        {
            float a = i * Mathf.PI * 2f / 9f;
            GameObject s = Instantiate(rockModel, fire.transform, new Vector3(Mathf.Cos(a) * 0.95f, 0f, Mathf.Sin(a) * 0.95f));
            s.transform.localScale = Vector3.one * 0.45f;
            s.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            s.GetComponent<Renderer>().sharedMaterial = stone;
            MakeStatic(s);
        }
        Prim(PrimitiveType.Cylinder, "Embers", fire.transform, new Vector3(0, 0.02f, 0), new Vector3(1.4f, 0.02f, 1.4f), embers, false);

        // Wood pile (shown when the player has collected the firewood)
        GameObject pile = new GameObject("FirewoodPile");
        pile.transform.SetParent(fire.transform, false);
        for (int i = 0; i < 5; i++)
        {
            GameObject log = Prim(PrimitiveType.Cylinder, "Log", pile.transform, new Vector3(0, 0.35f, 0), new Vector3(0.14f, 0.45f, 0.14f), bark, false);
            log.transform.localRotation = Quaternion.Euler(0f, i * 72f, 0f) * Quaternion.Euler(30f, 0f, 0f);
            log.transform.localPosition = log.transform.localRotation * new Vector3(0, -0.05f, 0) + new Vector3(0, 0.33f, 0);
        }

        ParticleSystem flames = MakeFlames(fire.transform, additive);
        ParticleSystem smoke = MakeSmoke(fire.transform, smokeMat);
        ParticleSystem sparks = MakeSparks(fire.transform, additive);

        Light light = new GameObject("FireLight").AddComponent<Light>();
        light.transform.SetParent(fire.transform, false);
        light.transform.localPosition = new Vector3(0, 0.8f, 0);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.55f, 0.22f);
        light.range = 14f;
        light.lightmapBakeType = LightmapBakeType.Realtime;
        light.gameObject.AddComponent<FireFlicker>();

        AudioSource crackle = fire.AddComponent<AudioSource>();
        crackle.clip = Load<AudioClip>(Audio + "campfire_loop.wav");
        crackle.loop = true;
        crackle.playOnAwake = false;
        crackle.spatialBlend = 1f;
        crackle.maxDistance = 25f;
        crackle.rolloffMode = AudioRolloffMode.Linear;

        SphereCollider click = fire.AddComponent<SphereCollider>();
        click.center = new Vector3(0, 0.4f, 0);
        click.radius = 1.1f;

        Campfire c = fire.AddComponent<Campfire>();
        c.fireEffects = new[] { flames, smoke, sparks };
        c.fireLight = light;
        c.crackleSound = crackle;
        c.firewoodPile = pile;
        return c;
    }

    static void BuildTent(Transform parent, Material fabric, Material wood, Material metal, Material glass)
    {
        GameObject tent = Instantiate(Load<GameObject>(Models + "Tent.fbx"), parent, new Vector3(-6.5f, 0f, 5.5f));
        tent.name = "Tent (Blender model)";
        tent.transform.rotation = Quaternion.LookRotation(new Vector3(6.5f, 0f, -5.5f)) * Quaternion.Euler(0f, 180f, 0f);
        tent.GetComponent<Renderer>().sharedMaterials = new[] { fabric, wood };
        BoxCollider box = tent.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.85f, 0);
        box.size = new Vector3(2.6f, 1.7f, 3.3f);

        GameObject lanternModel = Load<GameObject>(Models + "Lantern.fbx");
        Vector3[] posts = { new Vector3(-3.6f, 0f, 3.2f), new Vector3(-8.8f, 0f, 1.8f) };
        foreach (Vector3 p in posts)
        {
            GameObject post = Prim(PrimitiveType.Cylinder, "LanternPost", parent, p + Vector3.up * 0.9f, new Vector3(0.08f, 0.9f, 0.08f), wood, true);
            MakeStatic(post);
            GameObject lantern = Instantiate(lanternModel, parent, p + Vector3.up * 1.8f);
            lantern.name = "Lantern (Blender model)";
            lantern.GetComponent<Renderer>().sharedMaterials = new[] { metal, glass };
            MakeStatic(lantern);

            // BAKED point light: its light is stored in the lightmaps / light probes.
            Light l = new GameObject("LanternLight (baked)").AddComponent<Light>();
            l.transform.SetParent(lantern.transform, false);
            l.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.4f);
            l.range = 7f;
            l.intensity = 2.5f;
            l.lightmapBakeType = LightmapBakeType.Baked;
        }
    }

    static void BuildSupplyCrate(Transform parent, Material planks, Material metal, ParticleSystem sparklePrefab)
    {
        GameObject crate = new GameObject("SupplyCrate");
        crate.transform.SetParent(parent);
        crate.transform.position = new Vector3(5.5f, 0f, 6f);
        crate.transform.rotation = Quaternion.Euler(0f, -30f, 0f);
        Transform c = crate.transform;

        Prim(PrimitiveType.Cube, "Box", c, new Vector3(0, 0.35f, 0), new Vector3(1.2f, 0.7f, 0.8f), planks, false);
        Prim(PrimitiveType.Cube, "Band", c, new Vector3(0, 0.35f, 0), new Vector3(1.22f, 0.1f, 0.82f), metal, false);
        Prim(PrimitiveType.Cube, "Matchbox", c, new Vector3(0.1f, 0.72f, 0f), new Vector3(0.2f, 0.06f, 0.12f), LitMaterial("Matchbox", new Color(0.85f, 0.15f, 0.1f), null, null, 0.3f), false);

        Transform lidPivot = new GameObject("LidPivot").transform;      // hinge at the back edge
        lidPivot.SetParent(c, false);
        lidPivot.localPosition = new Vector3(0f, 0.7f, 0.4f);
        Prim(PrimitiveType.Cube, "Lid", lidPivot, new Vector3(0f, 0.05f, -0.4f), new Vector3(1.24f, 0.1f, 0.84f), planks, false);

        BoxCollider box = crate.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.4f, 0);
        box.size = new Vector3(1.25f, 0.8f, 0.85f);

        crate.AddComponent<Animator>().runtimeAnimatorController = CreateCrateAnimation();

        GameObject fx = (GameObject)PrefabUtility.InstantiatePrefab(sparklePrefab.gameObject);
        fx.transform.SetParent(c, false);
        fx.transform.localPosition = new Vector3(0, 0.8f, 0);
        var main = fx.GetComponent<ParticleSystem>().main;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.None;

        crate.AddComponent<SupplyCrate>().sparkle = fx.GetComponent<ParticleSystem>();
    }

    static void BuildBenches(Transform parent, Material bark)
    {
        Vector3[] spots = { new Vector3(0f, 0.22f, -2.8f), new Vector3(2.6f, 0.22f, 1.6f), new Vector3(-2.6f, 0.22f, 1.6f) };
        foreach (Vector3 p in spots)
        {
            GameObject log = Prim(PrimitiveType.Cylinder, "LogBench", parent, p, new Vector3(0.45f, 0.9f, 0.45f), bark, true);
            log.transform.rotation = Quaternion.LookRotation(p) * Quaternion.Euler(0f, 90f, 90f);
            MakeStatic(log);
        }
    }

    static void BuildPushableCrates(Transform parent, Material planks)
    {
        Vector3[] spots = { new Vector3(-10f, 0.4f, -1f), new Vector3(-10.9f, 0.4f, -1.6f), new Vector3(-10.4f, 1.2f, -1.3f) };
        foreach (Vector3 p in spots)
        {
            GameObject crate = Prim(PrimitiveType.Cube, "PushableCrate", parent, p, Vector3.one * 0.8f, planks, true);
            Rigidbody rb = crate.AddComponent<Rigidbody>();
            rb.mass = 3f;
            crate.AddComponent<ImpactSound>();
        }
    }

    static void BuildWaterWheel(Transform parent, Material wood)
    {
        GameObject wheel = new GameObject("WaterWheel (hierarchy)");
        wheel.transform.SetParent(parent);
        wheel.transform.position = new Vector3(18.8f, 0.5f, 9.5f);
        wheel.transform.rotation = Quaternion.Euler(0f, 20f, 0f);

        // Frame (static children)
        foreach (float side in new[] { -0.7f, 0.7f })
        {
            GameObject post = Prim(PrimitiveType.Cube, "FramePost", wheel.transform, new Vector3(side, 0.4f, 0f), new Vector3(0.15f, 2.6f, 0.15f), wood, true);
            MakeStatic(post);
        }

        // CHILD: the axle that spins
        Transform axle = new GameObject("Axle").transform;
        axle.SetParent(wheel.transform, false);
        axle.localPosition = new Vector3(0f, 1.2f, 0f);
        GameObject shaft = Prim(PrimitiveType.Cylinder, "Shaft", axle, Vector3.zero, new Vector3(0.18f, 0.75f, 0.18f), wood, false);
        shaft.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        // GRANDCHILDREN: 8 paddles, each with a bucket (great-grandchild)
        var buckets = new Transform[8];
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            Transform paddle = new GameObject("Paddle_" + i).transform;
            paddle.SetParent(axle, false);
            paddle.localRotation = Quaternion.Euler(angle, 0f, 0f);
            Prim(PrimitiveType.Cube, "Spoke", paddle, new Vector3(0f, 0.75f, 0f), new Vector3(0.9f, 1.5f, 0.07f), wood, false);

            Transform bucket = Prim(PrimitiveType.Cube, "Bucket", paddle, new Vector3(0f, 1.55f, 0f), new Vector3(0.5f, 0.25f, 0.3f), wood, false).transform;
            buckets[i] = bucket;
        }

        WaterWheel script = wheel.AddComponent<WaterWheel>();
        script.axle = axle;
        script.buckets = buckets;
    }

    static void BuildBird(Transform parent, Material body, Material beakMat)
    {
        GameObject pathGo = new GameObject("BirdPath (Bezier curve)");
        pathGo.transform.SetParent(parent);
        BezierCurve curve = pathGo.AddComponent<BezierCurve>();

        float r = 22f, handle = 0.5523f * r;     // 4 cubic segments ≈ a circle
        float[] heights = { 11f, 15f, 10f, 14f };
        var pts = new Vector3[12];
        for (int k = 0; k < 4; k++)
        {
            float a = k * Mathf.PI * 0.5f;
            Vector3 anchor = new Vector3(Mathf.Cos(a) * r, heights[k], Mathf.Sin(a) * r);
            Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            pts[k * 3] = anchor;
            pts[k * 3 + 1] = anchor + tangent * handle + Vector3.up * 2f;
            pts[(k * 3 + 11) % 12] = anchor - tangent * handle - Vector3.up * 1.5f;
        }
        curve.points = pts;

        GameObject bird = new GameObject("Bird");
        bird.transform.SetParent(parent);
        bird.transform.localScale = Vector3.one * 2f;
        Transform b = bird.transform;
        Prim(PrimitiveType.Sphere, "Body", b, Vector3.zero, new Vector3(0.35f, 0.3f, 0.75f), body, false);
        Prim(PrimitiveType.Sphere, "Head", b, new Vector3(0f, 0.12f, 0.4f), Vector3.one * 0.26f, body, false);
        Prim(PrimitiveType.Cube, "Beak", b, new Vector3(0f, 0.1f, 0.57f), new Vector3(0.07f, 0.06f, 0.14f), beakMat, false);
        Transform left = new GameObject("LeftWing").transform; left.SetParent(b, false); left.localPosition = new Vector3(-0.15f, 0.06f, 0f);
        Prim(PrimitiveType.Cube, "Feathers", left, new Vector3(-0.42f, 0f, 0f), new Vector3(0.85f, 0.035f, 0.35f), body, false);
        Transform right = new GameObject("RightWing").transform; right.SetParent(b, false); right.localPosition = new Vector3(0.15f, 0.06f, 0f);
        Prim(PrimitiveType.Cube, "Feathers", right, new Vector3(0.42f, 0f, 0f), new Vector3(0.85f, 0.035f, 0.35f), body, false);

        WingFlap flap = bird.AddComponent<WingFlap>();
        flap.leftWing = left;
        flap.rightWing = right;
        bird.AddComponent<BezierMover>().curve = curve;
        bird.transform.position = curve.GetPoint(0f);
    }

    static void BuildFirewood(Transform parent, Material glow, ParticleSystem sparkle, Material additive)
    {
        Vector2[] spots =
        {
            // all within ~13 m of the campfire, so the search stays around the camp
            new Vector2(-9f, -4f), new Vector2(8f, -9f), new Vector2(11f, 4.5f),
            new Vector2(-7f, 10.5f), new Vector2(2f, 12.5f)
        };
        Transform group = new GameObject("Firewood").transform;
        group.SetParent(parent);
        for (int i = 0; i < spots.Length; i++)
        {
            Vector3 pos = new Vector3(spots[i].x, Ground(spots[i].x, spots[i].y) + 0.7f, spots[i].y);
            GameObject root = new GameObject("Firewood_" + (i + 1));
            root.transform.SetParent(group);
            root.transform.position = pos;

            GameObject log = Prim(PrimitiveType.Cylinder, "Log", root.transform, Vector3.zero, new Vector3(0.22f, 0.4f, 0.22f), glow, false);
            log.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            Light l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(root.transform, false);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.25f);
            l.range = 3.5f;
            l.intensity = 1.5f;
            l.lightmapBakeType = LightmapBakeType.Realtime;

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            Rigidbody rb = root.AddComponent<Rigidbody>();   // kinematic: moved by our script, still fires triggers
            rb.isKinematic = true;

            root.AddComponent<FirewoodPickup>().pickupEffect = sparkle;
        }
    }

    static ParticleSystem BuildFireflies(Transform parent, Material additive)
    {
        GameObject go = new GameObject("Fireflies");
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(0f, 1.5f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 5f;
        main.startSpeed = 0.2f;
        main.startSize = 0.08f;
        main.startColor = new Color(0.85f, 1f, 0.35f);
        main.maxParticles = 300;
        var emission = ps.emission; emission.rateOverTime = 0f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(50f, 2.5f, 50f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.4f;
        var colorLife = ps.colorOverLifetime; colorLife.enabled = true; colorLife.color = FadeInOut();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = additive;
        return ps;
    }

    static void BuildProbes(Transform parent)
    {
        // LIGHT PROBES: sample the baked light in space, so moving objects (player, trees) get it too.
        GameObject probesGo = new GameObject("LightProbes");
        probesGo.transform.SetParent(parent);
        var positions = new System.Collections.Generic.List<Vector3>();
        for (float x = -30f; x <= 30f; x += 6f)
            for (float z = -30f; z <= 30f; z += 6f)
            {
                float y = Ground(x, z);
                positions.Add(new Vector3(x, y + 0.5f, z));
                positions.Add(new Vector3(x, y + 3f, z));
            }
        probesGo.AddComponent<LightProbeGroup>().probePositions = positions.ToArray();

        // REFLECTION PROBE: a baked cubemap of the camp, used for reflections (water, metal).
        ReflectionProbe probe = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>();
        probe.transform.SetParent(parent);
        probe.transform.position = new Vector3(0f, 2f, 0f);
        probe.mode = ReflectionProbeMode.Baked;
        probe.size = new Vector3(80f, 25f, 80f);
    }

    static Volume BuildPostProcessing()
    {
        string path = "Assets/Settings/ForestPostProcess.asset";
        AssetDatabase.DeleteAsset(path);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.9f);
        Tonemapping tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        ColorAdjustments color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0f);
        color.saturation.Override(12f);
        color.colorFilter.Override(Color.white);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.25f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);

        GameObject go = new GameObject("PostProcessing (global volume)");
        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
        return volume;
    }

    // =====================================================================
    // PLAYER, CAMERA, MANAGERS
    // =====================================================================

    static PlayerController BuildPlayer()
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.layer = LayerMask.NameToLayer("Ignore Raycast");
        player.transform.position = new Vector3(0f, Ground(0f, -7f) + 0.05f, -7f);

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.75f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        GameObject jolleenAsset = Load<GameObject>(Jolleen + "Jolleen.fbx");
        if (jolleenAsset == null) Debug.LogError("[Forest Camp] Jolleen.fbx is not imported yet – wait for the import and run Build Scene again.");
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(jolleenAsset);
        model.name = "Jolleen (Mixamo)";
        model.transform.SetParent(player.transform, false);
        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = CreatePlayerAnimator();
        animator.applyRootMotion = false;

        Light flashlight = new GameObject("Flashlight (spot)").AddComponent<Light>();
        flashlight.transform.SetParent(player.transform, false);
        flashlight.transform.localPosition = new Vector3(0.25f, 1.3f, 0.3f);
        flashlight.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        flashlight.type = LightType.Spot;
        flashlight.spotAngle = 55f;
        flashlight.range = 25f;
        flashlight.intensity = 14f;
        flashlight.color = new Color(1f, 0.95f, 0.85f);
        flashlight.lightmapBakeType = LightmapBakeType.Realtime;
        flashlight.enabled = false;
        flashlight.gameObject.AddComponent<Flashlight>();

        player.AddComponent<PlayerPush>();
        PlayerController pc = player.AddComponent<PlayerController>();
        pc.animator = animator;
        return pc;
    }

    static Camera BuildCamera(PlayerController player, Rigidbody pinecone)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        Camera cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        go.AddComponent<AudioListener>();
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        CameraController follow = go.AddComponent<CameraController>();
        follow.target = player.transform;
        go.transform.position = player.transform.position + new Vector3(0f, follow.height, -follow.distance);
        go.transform.LookAt(player.transform.position + Vector3.up * follow.lookHeight);

        PlayerInteraction interaction = go.AddComponent<PlayerInteraction>();
        interaction.player = player.transform;
        interaction.pineconePrefab = pinecone;
        return cam;
    }

    static AudioManager BuildAudio()
    {
        GameObject go = new GameObject("AudioManager");
        AudioManager am = go.AddComponent<AudioManager>();
        am.dayAmbience = Loop(go, "forest_ambience.wav");
        am.nightAmbience = Loop(go, "night_crickets.wav");
        am.effects = go.AddComponent<AudioSource>();
        am.effects.playOnAwake = false;
        am.pickup = Load<AudioClip>(Audio + "pickup.wav");
        am.crateOpen = Load<AudioClip>(Audio + "crate_open.wav");
        am.fireIgnite = Load<AudioClip>(Audio + "fire_ignite.wav");
        am.thud = Load<AudioClip>(Audio + "thud.wav");
        am.click = Load<AudioClip>(Audio + "click.wav");
        am.whoosh = Load<AudioClip>(Audio + "whoosh.wav");
        am.wolfHowl = Load<AudioClip>(Audio + "wolf_howl.wav");
        am.win = Load<AudioClip>(Audio + "win.wav");
        return am;
    }

    static AudioSource Loop(GameObject go, string file)
    {
        AudioSource s = go.AddComponent<AudioSource>();
        s.clip = Load<AudioClip>(Audio + file);
        s.loop = true;
        s.playOnAwake = false;
        s.volume = 0.5f;
        return s;
    }

    static DayNightCycle BuildDayNight(Light sun, Volume volume, ParticleSystem fireflies)
    {
        DayNightCycle dn = new GameObject("DayNightCycle").AddComponent<DayNightCycle>();
        dn.sun = sun;
        dn.postProcessVolume = volume;
        dn.fireflies = fireflies;
        dn.sunColor = MakeGradient(new Color(1f, 0.95f, 0.85f), new Color(1f, 0.58f, 0.3f), new Color(0.35f, 0.4f, 0.7f));
        dn.fogColor = MakeGradient(new Color(0.72f, 0.76f, 0.78f), new Color(0.78f, 0.56f, 0.45f), new Color(0.05f, 0.07f, 0.13f));
        return dn;
    }

    // =====================================================================
    // UI
    // =====================================================================

    static Font font;

    static GameManager BuildUI()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        GameObject canvasGo = new GameObject("UI");
        canvasGo.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        GameManager gm = canvasGo.AddComponent<GameManager>();
        Transform root = canvasGo.transform;

        // HUD
        GameObject hud = Panel("HUD", root, Color.clear);
        hud.GetComponent<Image>().raycastTarget = false;
        gm.objectiveText = Label(hud.transform, "", 38, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1400, 60));
        gm.objectiveText.color = new Color(1f, 0.9f, 0.6f);
        gm.firewoodText = Label(hud.transform, "", 34, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -30), new Vector2(500, 110));
        gm.timeText = Label(hud.transform, "", 34, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(500, 60));
        gm.hintText = Label(hud.transform, "", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(1400, 60));
        gm.messageText = Label(hud.transform, "", 42, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1600, 70));
        Label(hud.transform, "Esc menu    M map    F flashlight    Right mouse: look around", 24, TextAnchor.LowerCenter,
              new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1400, 40)).color = new Color(1, 1, 1, 0.6f);
        gm.hudPanel = hud;

        // Start menu
        GameObject start = Panel("StartMenu", root, new Color(0.03f, 0.06f, 0.05f, 0.9f));
        Label(start.transform, "THE LAST CAMPFIRE", 96, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 360), new Vector2(1600, 120))
            .color = new Color(1f, 0.75f, 0.4f);
        Label(start.transform,
              "You are lost in the forest and the sun is going down.\n" +
              "Collect 5 pieces of glowing firewood, find the matches in the supply crate\n" +
              "and light the campfire before night falls – or the wolves will come.",
              32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 210), new Vector2(1600, 140));
        Label(start.transform,
              "W A S D  walk      Shift  run      Space  jump      Right mouse + move  look around\n" +
              "Left click  use (crate, campfire) / throw a pinecone      Mouse wheel  zoom\n" +
              "M  map view (orthographic)      F  flashlight      Esc  pause",
              28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1700, 140))
            .color = new Color(0.8f, 0.9f, 0.8f);
        gm.startButton = MakeButton(start.transform, "START", new Vector2(0, -150));
        gm.quitButton = MakeButton(start.transform, "QUIT", new Vector2(0, -260));
        gm.startPanel = start;

        // Pause menu
        GameObject pause = Panel("PauseMenu", root, new Color(0, 0, 0, 0.7f));
        Label(pause.transform, "PAUSED", 90, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(800, 120));
        gm.resumeButton = MakeButton(pause.transform, "RESUME", new Vector2(0, 60));
        gm.restartButton = MakeButton(pause.transform, "RESTART", new Vector2(0, -50));
        gm.pauseQuitButton = MakeButton(pause.transform, "QUIT", new Vector2(0, -160));
        gm.pausePanel = pause;

        // Win
        GameObject win = Panel("WinScreen", root, new Color(0.08f, 0.05f, 0.02f, 0.75f));
        Label(win.transform, "YOU MADE IT!", 96, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1400, 120))
            .color = new Color(1f, 0.75f, 0.35f);
        Label(win.transform, "The campfire keeps you warm and safe through the night.", 36, TextAnchor.MiddleCenter,
              new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 60));
        gm.winRestartButton = MakeButton(win.transform, "PLAY AGAIN", new Vector2(0, -80));
        gm.winPanel = win;

        // Lose
        GameObject lose = Panel("LoseScreen", root, new Color(0.02f, 0.03f, 0.08f, 0.85f));
        Label(lose.transform, "NIGHT HAS FALLEN", 90, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1400, 120))
            .color = new Color(0.6f, 0.7f, 1f);
        Label(lose.transform, "In the dark you hear the wolves howling...", 36, TextAnchor.MiddleCenter,
              new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 60));
        gm.loseRestartButton = MakeButton(lose.transform, "TRY AGAIN", new Vector2(0, -80));
        gm.losePanel = lose;

        // Debug menu (F1): FPS + toggles
        GameObject debugPanel = Panel("DebugMenu", root, new Color(0, 0, 0, 0.55f));
        RectTransform drt = debugPanel.GetComponent<RectTransform>();
        drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0, 0);
        drt.anchoredPosition = new Vector2(20, 20);
        drt.sizeDelta = new Vector2(470, 160);
        DebugMenu debug = canvasGo.AddComponent<DebugMenu>();
        debug.panel = debugPanel;
        debug.text = Label(debugPanel.transform, "", 26, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(16, -12), new Vector2(440, 140));
        debug.sun = RenderSettings.sun;
        debug.cameraData = Camera.main.GetComponent<UniversalAdditionalCameraData>();

        // Only the start menu is visible in the editor; GameManager switches panels at runtime.
        hud.SetActive(false); pause.SetActive(false); win.SetActive(false); lose.SetActive(false);
        return gm;
    }

    static GameObject Panel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static Text Label(Transform parent, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = box;
        Text t = go.GetComponent<Text>();
        t.font = font; t.text = text; t.fontSize = size; t.alignment = align;
        t.color = Color.white; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
        return t;
    }

    static Button MakeButton(Transform parent, string text, Vector2 pos)
    {
        GameObject go = new GameObject(text + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(380, 84);
        go.GetComponent<Image>().color = new Color(0.55f, 0.3f, 0.12f, 0.95f);
        Text label = Label(go.transform, text, 38, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 84));
        label.fontStyle = FontStyle.Bold;
        return go.GetComponent<Button>();
    }

    // =====================================================================
    // ASSETS: materials, prefabs, animations, particles
    // =====================================================================

    static Material LitMaterial(string name, Color color, string albedo, string normal, float smoothness,
                                string metallicMap = null, float metallic = 0f)
    {
        return Persist(LitCore(name, color, albedo, normal, smoothness, metallicMap, metallic));
    }

    static Material LitCore(string name, Color color, string albedo, string normal, float smoothness,
                            string metallicMap = null, float metallic = 0f)
    {
        Material m = NewMaterial(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        if (albedo != null) m.SetTexture("_BaseMap", Load<Texture2D>(albedo));
        if (normal != null)
        {
            m.SetTexture("_BumpMap", Load<Texture2D>(normal));
            m.EnableKeyword("_NORMALMAP");
        }
        if (metallicMap != null)
        {
            m.SetTexture("_MetallicGlossMap", Load<Texture2D>(metallicMap));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        m.enableInstancing = true;
        return m;
    }

    static Material EmissiveMaterial(string name, Color color, float intensity, Texture2D albedo = null)
    {
        Material m = LitCore(name, color, null, null, 0.3f);
        if (albedo != null) { m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", Color.white); }
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        return Persist(m);
    }

    static Material BarkMaterial()
    {
        // The bark texture is generated by our C# code (BarkTexture.cs) and saved as a PNG.
        string path = Tex + "ProceduralBark.png";
        Texture2D generated = BarkTexture.Generate(256);
        File.WriteAllBytes(path, generated.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        Material m = LitCore("Bark", Color.white, null, null, 0.1f);
        m.SetTexture("_BaseMap", Load<Texture2D>(path));
        m.SetTextureScale("_BaseMap", new Vector2(2f, 1f));   // repeat twice around the trunk
        return Persist(m);
    }

    static Material TentMaterial()
    {
        Material m = NewMaterial("TentFabric", "ForestCamp/BlinnPhong");
        m.SetTexture("_BaseMap", Load<Texture2D>(Tex + "Fabric_Albedo.png"));
        m.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
        m.SetTexture("_NormalMap", Load<Texture2D>(Tex + "Fabric_Normal.png"));
        m.SetTextureScale("_NormalMap", new Vector2(2f, 2f));
        m.SetFloat("_Shininess", 18f);
        return Persist(m);
    }

    static Material WaterMaterial()
    {
        Material m = NewMaterial("Water", "ForestCamp/Water");
        m.SetTexture("_NormalMap", Load<Texture2D>(Tex + "Water_Normal.png"));
        m.SetTexture("_NoiseMap", Load<Texture2D>(Tex + "Water_Noise.png"));
        return Persist(m);
    }

    static Material FoliageMaterial(string name, Color baseColor, Color tip, float wind, float bendHeight, bool grass)
    {
        Material m = NewMaterial(name, "ForestCamp/WindFoliage");
        m.SetColor("_BaseColor", baseColor);
        m.SetColor("_TipColor", tip);
        m.SetFloat("_WindStrength", wind);
        m.SetFloat("_BendHeight", bendHeight);
        m.SetFloat("_UseUVHeight", grass ? 1f : 0f);
        m.SetFloat("_WindSpeed", grass ? 2.2f : 1.3f);
        m.enableInstancing = true;
        return Persist(m);
    }

    static Material SkyMaterial()
    {
        Material m = NewMaterial("Sky", "Skybox/Panoramic");
        m.SetTexture("_MainTex", Load<Texture2D>(Tex + "Sky_Panorama.png"));
        m.SetFloat("_Mapping", 1f);       // latitude-longitude layout
        m.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
        m.SetFloat("_ImageType", 0f);     // 360 degrees
        m.SetFloat("_Exposure", 1.05f);
        m.SetFloat("_Rotation", 0f);
        return Persist(m);
    }

    static Material ParticleMaterial(string name, bool additiveBlend)
    {
        Material m = NewMaterial(name, "Universal Render Pipeline/Particles/Unlit");
        m.SetTexture("_BaseMap", Load<Texture2D>(Tex + "Particle_Soft.png"));
        m.SetFloat("_Surface", 1f);                         // transparent
        m.SetFloat("_Blend", additiveBlend ? 2f : 0f);      // 2 = additive, 0 = alpha
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additiveBlend ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", additiveBlend ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        return Persist(m);
    }

    static Material NewMaterial(string name, string shaderName)
    {
        AssetDatabase.DeleteAsset(Mats + name + ".mat");
        return new Material(Shader.Find(shaderName)) { name = name };
    }

    /// <summary>Saves the material as an asset AFTER all its properties are set.</summary>
    static Material Persist(Material m)
    {
        AssetDatabase.CreateAsset(m, Mats + m.name + ".mat");
        return m;
    }

    static ParticleSystem MakeFlames(Transform parent, Material mat)
    {
        ParticleSystem ps = NewParticles("Flames", parent, mat, new Vector3(0, 0.15f, 0));
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.85f, 0.35f));
        var emission = ps.emission; emission.rateOverTime = 45f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.1f));
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut();
        return ps;
    }

    static ParticleSystem MakeSmoke(Transform parent, Material mat)
    {
        ParticleSystem ps = NewParticles("Smoke", parent, mat, new Vector3(0, 1.2f, 0));
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startColor = new Color(0.35f, 0.35f, 0.35f, 0.35f);
        var emission = ps.emission; emission.rateOverTime = 6f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12f; shape.radius = 0.2f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.5f));
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut();
        return ps;
    }

    static ParticleSystem MakeSparks(Transform parent, Material mat)
    {
        ParticleSystem ps = NewParticles("Sparks", parent, mat, new Vector3(0, 0.4f, 0));
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
        main.startColor = new Color(1f, 0.7f, 0.3f);
        main.gravityModifier = -0.1f;
        var emission = ps.emission; emission.rateOverTime = 12f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 20f; shape.radius = 0.3f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.8f;
        return ps;
    }

    static ParticleSystem NewParticles(string name, Transform parent, Material mat, Vector3 localPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    static ParticleSystem CreateSparklePrefab(Material mat)
    {
        GameObject go = new GameObject("PickupSparkle");
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.3f), new Color(1f, 1f, 0.7f));
        main.gravityModifier = 0.4f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission; emission.rateOverTime = 0f; emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.25f;
        var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeInOut();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "PickupSparkle.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<ParticleSystem>();
    }

    static Rigidbody CreatePineconePrefab(Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Pinecone";
        go.transform.localScale = new Vector3(0.18f, 0.14f, 0.18f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.3f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        go.AddComponent<ImpactSound>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "Pinecone.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Rigidbody>();
    }

    /// <summary>KEYFRAME ANIMATION: crate lid 0° → 115° (overshoot) → 105°, smooth (eased) tangents.</summary>
    static RuntimeAnimatorController CreateCrateAnimation()
    {
        // The clip is edited by hand in the Animation window – never overwrite it once it exists.
        var existing = Load<RuntimeAnimatorController>(Anims + "Crate.controller");
        if (existing != null && Load<AnimationClip>(Anims + "Crate_Open.anim") != null) return existing;

        AnimationClip open = new AnimationClip { name = "Crate_Open" };
        AnimationCurve lid = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.7f, 115f), new Keyframe(1.0f, 105f, 0f, 0f));
        for (int i = 0; i < lid.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(lid, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(lid, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        SetLid(open, lid);
        SaveAsset(open, Anims + "Crate_Open.anim");

        AnimationClip closed = new AnimationClip { name = "Crate_Closed" };
        SetLid(closed, AnimationCurve.Constant(0f, 0.1f, 0f));
        SaveAsset(closed, Anims + "Crate_Closed.anim");

        string path = Anims + "Crate.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Open", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState closedState = sm.AddState("Closed"); closedState.motion = closed;
        AnimatorState openState = sm.AddState("Open"); openState.motion = open;
        sm.defaultState = closedState;
        AnimatorStateTransition t = closedState.AddTransition(openState);
        t.AddCondition(AnimatorConditionMode.If, 0f, "Open");
        t.hasExitTime = false;
        t.duration = 0f;
        return ctrl;
    }

    static void SetLid(AnimationClip clip, AnimationCurve x)
    {
        AnimationCurve zero = AnimationCurve.Constant(0f, x.keys[x.length - 1].time, 0f);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("LidPivot", typeof(Transform), "localEulerAnglesRaw.x"), x);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("LidPivot", typeof(Transform), "localEulerAnglesRaw.y"), zero);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("LidPivot", typeof(Transform), "localEulerAnglesRaw.z"), zero);
    }

    /// <summary>Animator: a 1D BLEND TREE (idle 0 → walk 0.5 → run 1) on "Speed" + a Jump state.</summary>
    static RuntimeAnimatorController CreatePlayerAnimator()
    {
        string path = Anims + "Player.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

        AnimatorState locomotion = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(Clip("Idle"), 0f);
        tree.AddChild(Clip("Walk"), 0.5f);
        tree.AddChild(Clip("Run"), 1f);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState jump = sm.AddState("Jump");
        jump.motion = Clip("Jump");
        AnimatorStateTransition toJump = locomotion.AddTransition(jump);
        toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
        toJump.hasExitTime = false;
        toJump.duration = 0.1f;
        AnimatorStateTransition back = jump.AddTransition(locomotion);
        back.hasExitTime = true;
        back.exitTime = 0.75f;
        back.duration = 0.25f;
        sm.defaultState = locomotion;
        return ctrl;
    }

    static AnimationClip Clip(string keyword)
    {
        string file = Directory.GetFiles(Jolleen + "Animations", "*.fbx").Where(f => f.EndsWith(".fbx")).First(f => f.Contains(keyword)).Replace('\\', '/');
        return AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
    }

    // =====================================================================
    // IMPORT + PROJECT SETTINGS
    // =====================================================================

    static void ConfigureImporters()
    {
        foreach (string n in new[] { "Ground_Normal", "Stone_Normal", "Fabric_Normal", "Water_Normal", "Planks_Normal" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(Tex + n + ".png");
            if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }
        // Texture filtering: trilinear + anisotropic for the ground seen at grazing angles.
        foreach (string n in new[] { "Ground_Albedo", "Ground_Normal" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(Tex + n + ".png");
            ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 8; ti.mipmapEnabled = true; ti.SaveAndReimport();
        }
        var sky = (TextureImporter)AssetImporter.GetAtPath(Tex + "Sky_Panorama.png");
        sky.mipmapEnabled = false; sky.wrapModeU = TextureWrapMode.Repeat; sky.wrapModeV = TextureWrapMode.Clamp; sky.SaveAndReimport();
        var particle = (TextureImporter)AssetImporter.GetAtPath(Tex + "Particle_Soft.png");
        particle.alphaIsTransparency = true; particle.wrapMode = TextureWrapMode.Clamp; particle.SaveAndReimport();
        var stoneMs = (TextureImporter)AssetImporter.GetAtPath(Tex + "Stone_MetallicSmoothness.png");
        stoneMs.sRGBTexture = false; stoneMs.SaveAndReimport();

        foreach (string m in new[] { "Tent", "Lantern", "PineTree", "Rock", "GrassTuft" })
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(Models + m + ".fbx");
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.generateSecondaryUV = true;      // lightmap UVs for baked lighting
            mi.importCameras = false;
            mi.importLights = false;
            mi.SaveAndReimport();
        }
    }

    static void ConfigureProject()
    {
        PlayerSettings.productName = "The Last Campfire";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;

        // Forward rendering path, so our custom shaders receive the point/spot lights.
        foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
            data.renderingMode = RenderingMode.Forward;
            EditorUtility.SetDirty(data);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
            urp.shadowDistance = 70f;
            EditorUtility.SetDirty(urp);
        }
    }

    // =====================================================================
    // SMALL HELPERS
    // =====================================================================

    static void CreateFolders()
    {
        foreach (string dir in new[] { "Assets/Art/Materials", "Assets/Art/Meshes", "Assets/Prefabs", "Assets/Animations", "Assets/Scenes", "Assets/Settings" })
        {
            if (AssetDatabase.IsValidFolder(dir)) continue;
            string parent = Path.GetDirectoryName(dir).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder(Path.GetDirectoryName(parent), Path.GetFileName(parent));
            AssetDatabase.CreateFolder(parent, Path.GetFileName(dir));
        }
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Instantiate(GameObject model, Transform parent, Vector3 position)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        return go;
    }

    static GameObject Place(GameObject model, Transform parent, Vector2 p, float scale)
    {
        GameObject go = Instantiate(model, parent, new Vector3(p.x, Ground(p.x, p.y) - 0.05f, p.y));
        go.transform.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    static Vector2 RandomPoint(float minRadius, float maxRadius)
    {
        float a = Rand(0f, Mathf.PI * 2f);
        float r = Mathf.Sqrt(Rand(minRadius * minRadius, maxRadius * maxRadius));   // even spread
        return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
    }

    static float Rand(float min, float max) => min + (float)random.NextDouble() * (max - min);

    static void MakeStatic(GameObject go)
    {
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                                   StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
    }

    static Gradient FadeInOut()
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    static Gradient MakeGradient(Color day, Color sunset, Color night)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(day, 0f), new GradientColorKey(sunset, 0.6f), new GradientColorKey(night, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    static void SaveAsset(Object asset, string path)
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
    }

    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
}
#endif
