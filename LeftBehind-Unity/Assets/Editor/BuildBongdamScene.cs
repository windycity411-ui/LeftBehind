using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Runtime;
using LeftBehind.World;
using LeftBehind.Player;

public static class BuildBongdamScene
{
    public const string DataPath = "Assets/Game/World/bongdam_blockout.json";
    public const string ScenePath = "Assets/Scenes/LB_Bongdam_Blockout.unity";

    [Serializable]
    private sealed class BuildingEntry
    {
        public string id;
        public string name;
        public float x, z, w, d, h;
        public bool isLandmark;
    }

    [Serializable]
    private sealed class RoadEntry
    {
        public float x, z, len, w, yaw;
    }

    [Serializable]
    private sealed class BongdamData
    {
        public double originLat;
        public double originLon;
        public float sizeM;
        public BuildingEntry[] buildings;
        public RoadEntry[] roads;
    }

    [MenuItem("LeftBehind/Build Bongdam OSM Blockout Scene")]
    public static void Build()
    {
        BuildInternal(includeStarterCharacter: false);
    }

    [MenuItem("LeftBehind/Build Bongdam OSM Blockout Scene (With Starter Assets)")]
    public static void BuildWithStarterAssets()
    {
        BuildInternal(includeStarterCharacter: true);
    }

    private static void BuildInternal(bool includeStarterCharacter)
    {
        if (!File.Exists(DataPath))
            throw new FileNotFoundException("Bongdam OSM blockout JSON missing: " + DataPath);

        string raw = File.ReadAllText(DataPath);
        var data = JsonUtility.FromJson<BongdamData>(raw);
        if (data == null || data.buildings == null || data.roads == null)
            throw new Exception("Invalid bongdam_blockout.json");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Ground covering 1000m x 1000m Bongdam blockout area
        float size = data.sizeM > 10f ? data.sizeM : 1000f;
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground_Bongdam";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
        var groundMat = CreateMat("Bongdam_Ground", new Color(0.28f, 0.30f, 0.27f));
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        // Materials (shared across generated objects for fast rendering)
        var roadMat = CreateMat("Bongdam_Road", new Color(0.16f, 0.16f, 0.18f));
        var bldgMat = CreateMat("Bongdam_Building", new Color(0.68f, 0.67f, 0.65f));
        var landmarkMat = CreateMat("Bongdam_Landmark", new Color(0.85f, 0.58f, 0.25f));

        // Roads
        var roadsRoot = new GameObject("OSM_Roads");
        for (int i = 0; i < data.roads.Length; ++i)
        {
            var r = data.roads[i];
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Road_" + i;
            go.transform.SetParent(roadsRoot.transform, false);
            go.transform.position = new Vector3(r.x, 0.02f, r.z);
            go.transform.rotation = Quaternion.Euler(0f, r.yaw, 0f);
            go.transform.localScale = new Vector3(r.len, 0.04f, r.w);
            go.GetComponent<Renderer>().sharedMaterial = roadMat;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        // Buildings
        var bldgsRoot = new GameObject("OSM_Buildings");
        Vector3 landmarkPos = Vector3.zero;
        for (int i = 0; i < data.buildings.Length; ++i)
        {
            var b = data.buildings[i];
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = b.isLandmark ? "Building_UrbanCenterPlaza" : ("Building_" + b.id);
            go.transform.SetParent(bldgsRoot.transform, false);
            go.transform.position = new Vector3(b.x, b.h * 0.5f, b.z);
            go.transform.localScale = new Vector3(b.w, b.h, b.d);
            go.GetComponent<Renderer>().sharedMaterial = b.isLandmark ? landmarkMat : bldgMat;
            if (b.isLandmark)
                landmarkPos = new Vector3(b.x, 0f, b.z);
        }

        // Session, HUD, Player & interactables near origin
        var sessionGo = new GameObject("GameSession");
        var session = sessionGo.AddComponent<GameSession>();
        session.mapName = "LB_Bongdam_Blockout";
        session.EnsureInitialized();
        if (landmarkPos != Vector3.zero)
            session.WorldMap.Landmarks.Add(new MapLandmark("plaza", "어반센터프라자", new Vec3(landmarkPos.x, 0f, landmarkPos.z)));

        var hud = sessionGo.AddComponent<BasicHudOverlay>();
        hud.session = session;

        var playerGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        playerGo.name = "Player";
        playerGo.transform.position = new Vector3(0f, 1f, 0f);
        var playerAdapter = playerGo.AddComponent<PlayerAdapter>();
        playerAdapter.session = session;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.AddComponent<Camera>();
        camGo.transform.SetParent(playerGo.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 2.2f, -4.5f);
        camGo.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

        bool attachedStarter = includeStarterCharacter && StarterCharacterUtility.AttachIfAvailable(playerGo);

        CreatePickup(session, "Pickup_ScrapWood", "ScrapWood", 6, new Vector3(2.2f, 0.5f, 2f), new Color(0.55f, 0.35f, 0.2f));
        CreatePickup(session, "Pickup_Rice", "Rice", 4, new Vector3(-2.0f, 0.5f, 2f), new Color(0.9f, 0.9f, 0.75f));
        CreateProp<LockerAdapter>(session, "HomeLocker", new Vector3(3.5f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 0.8f), new Color(0.3f, 0.4f, 0.55f));
        CreateProp<CropPlotAdapter>(session, "CropPlot_01", new Vector3(0f, 0.15f, 4.0f), new Vector3(1.5f, 0.3f, 1.5f), new Color(0.35f, 0.22f, 0.1f));
        CreateProp<WorkbenchAdapter>(session, "Workbench", new Vector3(-3.0f, 0.5f, 0f), new Vector3(1.4f, 1.0f, 0.8f), new Color(0.6f, 0.45f, 0.25f));
        CreateProp<CooktopAdapter>(session, "Cooktop", new Vector3(-3.0f, 0.4f, -2.5f), new Vector3(1.0f, 0.8f, 0.8f), new Color(0.75f, 0.3f, 0.2f));
        CreateProp<GeneratorAdapter>(session, "Generator_Main", new Vector3(3.5f, 0.5f, -2.5f), new Vector3(1.0f, 0.9f, 0.7f), new Color(0.25f, 0.5f, 0.3f));
        var sw = CreateProp<PowerSwitchAdapter>(session, "PowerSwitch_Lobby", new Vector3(-1.8f, 1.0f, -3.5f), new Vector3(0.5f, 0.8f, 0.3f), new Color(0.85f, 0.75f, 0.2f));
        sw.regionId = "lobby";

        string dir = Path.GetDirectoryName(ScenePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new Exception("Failed to save scene: " + ScenePath);

        AssetDatabase.Refresh();
        Debug.Log($"BONGDAM SCENE BUILT {ScenePath} (buildings={data.buildings.Length}, roads={data.roads.Length}, starter={(attachedStarter ? "yes" : "no")}) {Application.unityVersion}");
    }

    private static Material CreateMat(string name, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader) { name = name, color = color };
        return mat;
    }

    private static void CreatePickup(GameSession session, string name, string itemId, int count, Vector3 pos, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.6f;
        go.GetComponent<Renderer>().sharedMaterial = CreateMat(name, color);
        var p = go.AddComponent<PickupAdapter>();
        p.session = session;
        p.targetId = name;
        p.itemId = itemId;
        p.count = count;
    }

    private static T CreateProp<T>(GameSession session, string name, Vector3 pos, Vector3 scale, Color color)
        where T : InteractableAdapterBase
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = CreateMat(name, color);
        var comp = go.AddComponent<T>();
        comp.session = session;
        comp.targetId = name;
        return comp;
    }
}
