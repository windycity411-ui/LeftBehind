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

    // Map & building standard specs
    public const float MapScale = 0.5f;             // 전체 맵 축소 비율 (1000m -> 500m)
    public const float FloorHeight = 3.2f;          // 층고 3.2m
    public const int ApartmentMaxFloors = 4;        // 아파트 최대 4층 (12.8m)
    public const int CommercialMaxFloors = 2;       // 상가 최대 2층 (6.4m)
    public const float ApartmentRoomSize = 8.0f;    // 아파트 룸 가로/세로 8m x 8m
    public const float CommercialRoomSize = 16.0f;  // 상가 룸 가로/세로 = 아파트의 2배 (16m x 16m)
    public const float StairwellWidth = 5.2f;       // 양방향 U자형 계단실 폭 5.2m (올라감/내려감 2레인)
    public const string Building202Id = "626597540";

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
        // The committed LB_Bongdam_Blockout scene has hand edits (202 V4). Regenerating overwrites them, so ask first.
        if (File.Exists(ScenePath) && !Application.isBatchMode &&
            !EditorUtility.DisplayDialog("봉담 씬 재생성",
                "이미 있는 LB_Bongdam_Blockout 씬을 새로 만듭니다. 씬에 손으로 고친 내용(202동 V4 등)은 모두 사라집니다. 계속할까요?",
                "재생성", "취소"))
            return;

        if (!File.Exists(DataPath))
            throw new FileNotFoundException("Bongdam OSM blockout JSON missing: " + DataPath);

        string raw = File.ReadAllText(DataPath);
        var data = JsonUtility.FromJson<BongdamData>(raw);
        if (data == null || data.buildings == null || data.roads == null)
            throw new Exception("Invalid bongdam_blockout.json");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Scaled ground (1000m * MapScale = 500m x 500m) textured with village_map_ground.jpg
        float size = (data.sizeM > 10f ? data.sizeM : 1000f) * MapScale;
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground_Bongdam";
        ground.transform.position = Vector3.zero;
        // Unity Plane UVs point -X/-Z by default; rotate 180 deg Y so North (+Z) matches top of texture.
        ground.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        ground.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
        var groundMat = CreateMat("Village_Ground", new Color(0.92f, 0.92f, 0.90f));
        if (groundMat.HasProperty("_Smoothness"))
            groundMat.SetFloat("_Smoothness", 0.06f);
        var groundTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/World/village_map_ground.jpg");
        if (groundTex != null)
            groundMat.mainTexture = groundTex;
        else
            groundMat.color = new Color(0.28f, 0.35f, 0.24f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.color = new Color(1.0f, 0.96f, 0.88f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        var roadMat = CreateMat("Village_Road_Asphalt", new Color(0.19f, 0.20f, 0.22f));
        var laneMat = CreateMat("Village_Road_Lane", new Color(0.76f, 0.68f, 0.40f));
        var vergeMat = CreateMat("Village_Road_Verge", new Color(0.28f, 0.34f, 0.22f));
        var aptMat = CreateMat("Village_Apartment", new Color(0.72f, 0.70f, 0.66f));
        var shopMat = CreateMat("Village_Commercial", new Color(0.62f, 0.66f, 0.70f));
        var landmarkMat = CreateMat("Village_Landmark", new Color(0.85f, 0.58f, 0.25f));
        if (roadMat.HasProperty("_Smoothness")) roadMat.SetFloat("_Smoothness", 0.10f);
        if (vergeMat.HasProperty("_Smoothness")) vergeMat.SetFloat("_Smoothness", 0.05f);

        // Roads (scaled by MapScale) with green shoulder verge + asphalt surface + subtle center line
        var roadsRoot = new GameObject("Village_Roads");
        var foliageRoot = new GameObject("Village_Greenery");
        var trunkMat = CreateMat("Tree_Trunk", new Color(0.32f, 0.24f, 0.16f));
        var leafMat = CreateMat("Tree_Canopy", new Color(0.24f, 0.38f, 0.20f));

        for (int i = 0; i < data.roads.Length; ++i)
        {
            var r = data.roads[i];
            float len = r.len * MapScale;
            float w = Mathf.Max(2.0f, r.w * MapScale);
            Quaternion rot = Quaternion.Euler(0f, r.yaw, 0f);
            Vector3 center = new Vector3(r.x * MapScale, 0f, r.z * MapScale);

            // Soft green roadside verge
            var verge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            verge.name = "RoadVerge_" + i;
            verge.transform.SetParent(roadsRoot.transform, false);
            verge.transform.position = center + new Vector3(0f, 0.01f, 0f);
            verge.transform.rotation = rot;
            verge.transform.localScale = new Vector3(len + 0.8f, 0.02f, w + 3.2f);
            verge.GetComponent<Renderer>().sharedMaterial = vergeMat;
            UnityEngine.Object.DestroyImmediate(verge.GetComponent<Collider>());

            // Asphalt roadbed
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Road_" + i;
            go.transform.SetParent(roadsRoot.transform, false);
            go.transform.position = center + new Vector3(0f, 0.025f, 0f);
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(len, 0.03f, w);
            go.GetComponent<Renderer>().sharedMaterial = roadMat;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());

            // Weathered center lane line on wide arterial roads
            if (w >= 5.5f && len >= 8f)
            {
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.name = "RoadLane_" + i;
                line.transform.SetParent(roadsRoot.transform, false);
                line.transform.position = center + new Vector3(0f, 0.044f, 0f);
                line.transform.rotation = rot;
                line.transform.localScale = new Vector3(len - 1.5f, 0.008f, 0.18f);
                line.GetComponent<Renderer>().sharedMaterial = laneMat;
                UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());
            }

            // Simple roadside street trees along major boulevards
            if (w >= 6.0f && len >= 28f)
            {
                Vector3 roadDir = rot * Vector3.right;
                Vector3 right = rot * Vector3.forward;
                float sideOffset = w * 0.5f + 2.2f;
                int count = Mathf.Min(4, Mathf.Max(1, Mathf.FloorToInt(len / 28f)));
                for (int t = 0; t < count; ++t)
                {
                    float along = ((t + 0.5f) / count - 0.5f) * (len * 0.8f);
                    float side = (t % 2 == 0) ? sideOffset : -sideOffset;
                    SpawnSimpleTree(foliageRoot.transform, center + roadDir * along + right * side, trunkMat, leafMat);
                }
            }
        }

        // Buildings (scaled positions & footprints; heights capped to 4F apt / 2F commercial)
        var bldgsRoot = new GameObject("OSM_Buildings");
        Vector3 landmarkPos = Vector3.zero;
        Vector3 home202Center = Vector3.zero;
        bool has202 = false;

        float aptMaxH = ApartmentMaxFloors * FloorHeight;     // 12.8m
        float shopMaxH = CommercialMaxFloors * FloorHeight;    // 6.4m

        for (int i = 0; i < data.buildings.Length; ++i)
        {
            var b = data.buildings[i];
            float bx = b.x * MapScale;
            float bz = b.z * MapScale;

            if (b.id == Building202Id || b.name == "202동")
            {
                home202Center = new Vector3(bx, 0f, bz);
                has202 = true;
                continue; // Built as enterable 4-floor prototype below
            }

            bool isApartment = !string.IsNullOrEmpty(b.name) && b.name.EndsWith("동", StringComparison.Ordinal);
            float bw = Mathf.Max(isApartment ? ApartmentRoomSize : CommercialRoomSize * 0.5f, b.w * MapScale);
            float bd = Mathf.Max(isApartment ? ApartmentRoomSize : CommercialRoomSize * 0.5f, b.d * MapScale);
            float bh = isApartment ? Mathf.Min(b.h, aptMaxH) : Mathf.Min(b.h, shopMaxH);
            bh = Mathf.Max(FloorHeight, bh);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = b.isLandmark ? "Building_UrbanCenterPlaza" : (string.IsNullOrEmpty(b.name) ? ("Building_" + b.id) : ($"Building_{b.name}_{b.id}"));
            go.transform.SetParent(bldgsRoot.transform, false);
            go.transform.position = new Vector3(bx, bh * 0.5f, bz);
            go.transform.localScale = new Vector3(bw, bh, bd);
            go.GetComponent<Renderer>().sharedMaterial = b.isLandmark ? landmarkMat : (isApartment ? aptMat : shopMat);

            if (b.isLandmark)
                landmarkPos = new Vector3(bx, 0f, bz);
        }

        // Build enterable 4-floor prototype for 202동
        if (!has202)
            home202Center = Vector3.zero;
        var sessionGo = new GameObject("GameSession");
        var session = sessionGo.AddComponent<GameSession>();
        session.mapName = "LB_Bongdam_Blockout";
        session.EnsureInitialized();
        session.WorldMap.Landmarks.Add(new MapLandmark("home202", "202동 (거점)", new Vec3(home202Center.x, 0f, home202Center.z)));
        if (landmarkPos != Vector3.zero)
            session.WorldMap.Landmarks.Add(new MapLandmark("plaza", "중앙상가", new Vec3(landmarkPos.x, 0f, landmarkPos.z)));

        BuildApartment202Prototype(bldgsRoot.transform, home202Center, session);

        var hud = sessionGo.AddComponent<BasicHudOverlay>();
        hud.session = session;

        // Player spawns on 202동 2층 (y = FloorHeight = 3.2m)
        float floor2Y = FloorHeight;
        var playerGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        playerGo.name = "Player";
        playerGo.transform.position = home202Center + new Vector3(0f, includeStarterCharacter ? floor2Y : (floor2Y + 1.0f), -0.5f);
        var playerAdapter = playerGo.AddComponent<PlayerAdapter>();
        playerAdapter.session = session;

        var wallFade = sessionGo.AddComponent<IndoorWallTransparency>();
        wallFade.session = session;
        wallFade.playerTransform = playerGo.transform;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.AddComponent<Camera>();
        camGo.transform.SetParent(playerGo.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 2.2f, -4.5f);
        camGo.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

        bool attachedStarter = includeStarterCharacter && StarterCharacterUtility.AttachIfAvailable(playerGo, preservePosition: true);

        // Survivor model for the player (replaces the capsule / Starter armature at runtime) if the assets are set up.
        var playerModels = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        if (playerModels != null)
        {
            var binder = playerGo.AddComponent<PlayerAppearanceBinder>();
            binder.session = session;
            binder.models = playerModels;
            binder.adapter = playerAdapter;
        }

        // 202동 2층 base props + initial quest item "엄마의 일기장"
        Vector3 f2Base = home202Center + new Vector3(0f, floor2Y, 0f);
        var diary = CreateProp<QuestItemAdapter>(session, "MomsDiary", f2Base + new Vector3(-2.6f, 0.35f, 2.2f), new Vector3(0.45f, 0.12f, 0.35f), new Color(0.92f, 0.80f, 0.38f));
        diary.displayName = "엄마의 일기장";
        diary.questId = "q_moms_diary";

        CreateProp<LockerAdapter>(session, "HomeLocker", f2Base + new Vector3(2.8f, 0.75f, 2.8f), new Vector3(0.8f, 1.5f, 0.8f), new Color(0.3f, 0.4f, 0.55f));
        CreateProp<WorkbenchAdapter>(session, "Workbench", f2Base + new Vector3(-2.8f, 0.5f, -0.5f), new Vector3(1.4f, 1.0f, 0.8f), new Color(0.6f, 0.45f, 0.25f));
        CreateProp<CooktopAdapter>(session, "Cooktop", f2Base + new Vector3(-2.8f, 0.4f, -2.5f), new Vector3(1.0f, 0.8f, 0.8f), new Color(0.75f, 0.3f, 0.2f));

        // 1층 앞마당 props (outside 202동 south entrance)
        Vector3 yardBase = home202Center + new Vector3(0f, 0f, -7.5f);
        CreatePickup(session, "Pickup_ScrapWood", "ScrapWood", 6, yardBase + new Vector3(2.2f, 0.3f, 0f), new Color(0.55f, 0.35f, 0.2f));
        CreatePickup(session, "Pickup_Rice", "Rice", 4, yardBase + new Vector3(-2.0f, 0.3f, 0f), new Color(0.9f, 0.9f, 0.75f));
        CreateProp<CropPlotAdapter>(session, "CropPlot_01", yardBase + new Vector3(0f, 0.15f, -2.0f), new Vector3(1.5f, 0.3f, 1.5f), new Color(0.35f, 0.22f, 0.1f));
        // Survivor NPC models (Minji etc.) next to the front-yard crop plot, if the survivor assets are set up.
        var npcModels = AssetDatabase.LoadAssetAtPath<SurvivorModelSet>(SurvivorAssetSetup.ModelSetPath);
        if (npcModels != null)
        {
            var npcRoot = new GameObject("NpcVisuals");
            npcRoot.transform.position = yardBase + new Vector3(-1.8f, 0f, -2.0f);
            var spawner = npcRoot.AddComponent<NpcVisualSpawner>();
            spawner.session = session;
            spawner.models = npcModels;
        }
        CreateProp<GeneratorAdapter>(session, "Generator_Main", yardBase + new Vector3(4.0f, 0.45f, 1.0f), new Vector3(1.0f, 0.9f, 0.7f), new Color(0.25f, 0.5f, 0.3f));
        var sw = CreateProp<PowerSwitchAdapter>(session, "PowerSwitch_Lobby", f2Base + new Vector3(2.8f, 1.0f, -2.8f), new Vector3(0.5f, 0.8f, 0.3f), new Color(0.85f, 0.75f, 0.2f));
        sw.regionId = "lobby";
        // 202 V4 dressing (Dex): landscape, architecture and interior meshes.
        Bongdam202.Dress();
        Real202.Dress();

        string dir = Path.GetDirectoryName(ScenePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new Exception("Failed to save scene: " + ScenePath);

        AssetDatabase.Refresh();
        Debug.Log($"BONGDAM SCENE BUILT {ScenePath} (scale={MapScale}, aptMaxF={ApartmentMaxFloors}, shopMaxF={CommercialMaxFloors}, room={ApartmentRoomSize}m/{CommercialRoomSize}m, starter={(attachedStarter ? "yes" : "no")}) {Application.unityVersion}");
    }

    // Enterable 4-floor apartment prototype for 202동:
    // Room = 8m x 8m (x: -4..+4, z: -4..+4), Stairwell = 4m x 8m (x: +4..+8, z: -4..+4), FloorHeight = 3.2m
    private static void BuildApartment202Prototype(Transform parent, Vector3 origin, GameSession session)
    {
        var root = new GameObject("Building_202_Prototype");
        root.transform.SetParent(parent, false);
        root.transform.position = origin;

        var floorMat = CreateMat("Apt202_Floor", new Color(0.76f, 0.73f, 0.67f));
        var wallMat = CreateMat("Apt202_Wall", new Color(0.84f, 0.82f, 0.77f));
        var stairUpMat = CreateMat("Apt202_StairUp", new Color(0.36f, 0.62f, 0.48f));
        var stairDownMat = CreateMat("Apt202_StairDown", new Color(0.38f, 0.52f, 0.72f));
        var roofMat = CreateMat("Apt202_Roof", new Color(0.45f, 0.46f, 0.48f));
        var doorMat = CreateMat("Apt202_Door", new Color(0.46f, 0.30f, 0.16f));

        float halfRoom = ApartmentRoomSize * 0.5f;   // 4.0m
        float slabThick = 0.2f;
        float wallThick = 0.25f;
        float wallH = FloorHeight - slabThick;

        for (int f = 0; f < ApartmentMaxFloors; ++f)
        {
            float topY = f * FloorHeight;
            float slabCenterY = topY - slabThick * 0.5f;
            var floorGo = new GameObject($"Floor_{f + 1}F");
            floorGo.transform.SetParent(root.transform, false);

            // Room floor slab (8m x 8m, centered at x=0, z=0)
            MakeBox(floorGo.transform, "RoomSlab", new Vector3(0f, slabCenterY, 0f),
                new Vector3(ApartmentRoomSize, slabThick, ApartmentRoomSize), floorMat);

            // South hallway landing across full stairwell width (z: -4.0..-1.5)
            // Connects room doorway, East UP lane start, and West DOWN lane arrival on every floor.
            float stairAreaCenterX = halfRoom + StairwellWidth * 0.5f;   // 6.6m
            MakeBox(floorGo.transform, "StairLanding_South", new Vector3(stairAreaCenterX, slabCenterY, -2.75f),
                new Vector3(StairwellWidth, slabThick, 2.5f), floorMat);

            if (f == 0)
            {
                // Solid base under ground floor stairwell
                MakeBox(floorGo.transform, "StairGround_Fill", new Vector3(stairAreaCenterX, slabCenterY, 1.25f),
                    new Vector3(StairwellWidth, slabThick, 5.5f), floorMat);
            }

            float wallMidY = topY + wallH * 0.5f;
            // West wall (solid)
            MakeBox(floorGo.transform, "Wall_West", new Vector3(-halfRoom, wallMidY, 0f),
                new Vector3(wallThick, wallH, ApartmentRoomSize), wallMat);
            // North wall (solid)
            MakeBox(floorGo.transform, "Wall_North", new Vector3(StairwellWidth * 0.5f, wallMidY, halfRoom),
                new Vector3(ApartmentRoomSize + StairwellWidth, wallH, wallThick), wallMat);
            // East outer stairwell wall (solid)
            MakeBox(floorGo.transform, "Wall_East", new Vector3(halfRoom + StairwellWidth, wallMidY, 0f),
                new Vector3(wallThick, wallH, ApartmentRoomSize), wallMat);

            // South wall: leave front entrance open on 1F
            if (f == 0)
            {
                MakeBox(floorGo.transform, "Wall_South_Left", new Vector3(-2.4f, wallMidY, -halfRoom),
                    new Vector3(3.2f, wallH, wallThick), wallMat);
                MakeBox(floorGo.transform, "Wall_South_Right", new Vector3(4.05f, wallMidY, -halfRoom),
                    new Vector3(7.9f, wallH, wallThick), wallMat);
            }
            else
            {
                // Low safety parapet on upper floors so third-person camera stays unobstructed
                MakeBox(floorGo.transform, "Parapet_South", new Vector3(StairwellWidth * 0.5f, topY + 0.55f, -halfRoom),
                    new Vector3(ApartmentRoomSize + StairwellWidth, 1.1f, wallThick), wallMat);
            }

            // Partition wall between Room and Stairwell (x=+4.0), with framed doorway & interactive door
            MakeBox(floorGo.transform, "Wall_RoomDivider_North", new Vector3(halfRoom, wallMidY, 1.4f),
                new Vector3(wallThick, wallH, 5.2f), wallMat);
            // Door width halved after the 2026-12-23 play test (1.9 m -> 0.95 m); the cap wall fills the rest.
            MakeBox(floorGo.transform, "Wall_RoomDivider_SouthCap", new Vector3(halfRoom, wallMidY, -3.075f),
                new Vector3(wallThick, wallH, 1.85f), wallMat);
            CreateInteractiveDoor(floorGo.transform, session, $"RoomDoor_{f + 1}F", $"{f + 1}층 방문",
                new Vector3(halfRoom, topY, -1.2f), new Vector3(0.14f, 2.2f, 0.95f),
                new Vector3(0f, 1.1f, -0.475f), -90f, doorMat);

            // Front entrance door on 1F south wall
            if (f == 0)
            {
                CreateInteractiveDoor(floorGo.transform, session, "FrontDoor_1F", "1층 현관문",
                    new Vector3(-0.8f, topY, -halfRoom), new Vector3(0.9f, 2.2f, 0.14f),
                    new Vector3(0.45f, 1.1f, 0f), 90f, doorMat);
            }

            // Two-way U-turn switchback staircase connecting floor f <-> f+1 with gentle ~24.6 deg slope:
            //   UP:   South landing -> East lane (x=7.85) -> Mid-landing (z=+2..+4, +1.6m) -> West lane (x=5.35) -> Next floor south landing
            //   DOWN: Next floor south landing -> West lane -> Mid-landing -> East lane -> Lower floor south landing
            if (f < ApartmentMaxFloors - 1)
            {
                float laneWidth = 2.3f;
                float eastLaneX = halfRoom + StairwellWidth - 0.15f - laneWidth * 0.5f; // 7.9m
                float westLaneX = halfRoom + 0.15f + laneWidth * 0.5f;                  // 5.3m
                float midY = f * FloorHeight + FloorHeight * 0.5f;                      // +1.6m mid-landing

                // Mid-landing slab at north end of stairwell
                MakeBox(floorGo.transform, $"MidLanding_{f + 1}to{f + 2}F",
                    new Vector3(stairAreaCenterX, midY - slabThick * 0.5f, 3.0f),
                    new Vector3(StairwellWidth, slabThick, 2.0f), floorMat);

                // Lower flight (East lane, green tint = UP from floor f): south landing (f) <-> mid-landing
                CreateStairFlight(floorGo.transform, $"StairFlight_Lower_{f + 1}F",
                    new Vector3(eastLaneX, f * FloorHeight, -1.75f),
                    new Vector3(eastLaneX, midY, 2.25f),
                    laneWidth, stairUpMat, wallMat);

                // Upper flight (West lane, blue tint = UP to floor f+1 / DOWN to floor f): mid-landing <-> next floor south landing (f+1)
                CreateStairFlight(floorGo.transform, $"StairFlight_Upper_{f + 1}to{f + 2}F",
                    new Vector3(westLaneX, midY, 2.25f),
                    new Vector3(westLaneX, (f + 1) * FloorHeight, -1.75f),
                    laneWidth, stairDownMat, wallMat);

                // Low center marker strip (no tall divider blocking view or raycasts)
                var strip = MakeBox(floorGo.transform, $"StairDivider_{f + 1}F",
                    new Vector3(stairAreaCenterX, midY + 0.05f, 0.25f),
                    new Vector3(0.14f, 0.12f, 3.8f), wallMat);
                UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
            }
        }

        // Roof cap above 4F
        MakeBox(root.transform, "Roof", new Vector3(StairwellWidth * 0.5f, ApartmentMaxFloors * FloorHeight + 0.1f, 0f),
            new Vector3(ApartmentRoomSize + StairwellWidth + 0.4f, 0.2f, ApartmentRoomSize + 0.4f), roofMat);
    }

    private static void CreateStairFlight(Transform parent, string name, Vector3 start, Vector3 end,
        float width, Material stairMat, Material treadMat)
    {
        Vector3 delta = end - start;
        float horiz = Mathf.Abs(delta.z);
        float length = delta.magnitude;
        Vector3 mid = (start + end) * 0.5f;
        float pitch = -Mathf.Atan2(delta.y, delta.z) * Mathf.Rad2Deg;
        // Handle flights running toward -Z (upper return flight)
        if (delta.z < 0f)
            pitch = -Mathf.Atan2(delta.y, -delta.z) * Mathf.Rad2Deg;

        // Smooth walkable collider ramp underneath (zero snagging going up or down)
        var ramp = MakeBox(parent, name + "_Ramp", mid - new Vector3(0f, 0.1f, 0f),
            new Vector3(width, 0.2f, length), stairMat);
        ramp.transform.localRotation = Quaternion.Euler(delta.z >= 0f ? pitch : -pitch, 0f, 0f);

        // Visual step treads (no collider so movement stays silky smooth)
        int steps = 8;
        float stepDepth = horiz / steps;
        float stepHeight = delta.y / steps;
        for (int s = 0; s < steps; ++s)
        {
            float t = (s + 0.5f) / steps;
            Vector3 p = Vector3.Lerp(start, end, t);
            var tread = MakeBox(parent, $"{name}_Step_{s}", new Vector3(p.x, p.y - stepHeight * 0.5f, p.z),
                new Vector3(width, Mathf.Abs(stepHeight), stepDepth), treadMat);
            UnityEngine.Object.DestroyImmediate(tread.GetComponent<Collider>());
        }
    }

    private static void CreateInteractiveDoor(Transform parent, GameSession session, string id, string label,
        Vector3 hingeLocalPos, Vector3 panelScale, Vector3 panelLocalOffset, float openAngle, Material mat)
    {
        var pivotGo = new GameObject(id);
        pivotGo.transform.SetParent(parent, false);
        pivotGo.transform.localPosition = hingeLocalPos;

        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = id + "_Panel";
        panel.transform.SetParent(pivotGo.transform, false);
        panel.transform.localPosition = panelLocalOffset;
        panel.transform.localScale = panelScale;
        panel.GetComponent<Renderer>().sharedMaterial = mat;

        var door = pivotGo.AddComponent<RoomDoorAdapter>();
        door.session = session;
        door.targetId = id;
        door.doorLabel = label;
        door.openAngle = openAngle;
        door.pivot = pivotGo.transform;
    }

    private static GameObject MakeBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private static void SpawnSimpleTree(Transform parent, Vector3 pos, Material trunkMat, Material leafMat)
    {
        var tree = new GameObject("Tree");
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 1.3f, 0f);
        trunk.transform.localScale = new Vector3(0.32f, 1.3f, 0.32f);
        trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;
        UnityEngine.Object.DestroyImmediate(trunk.GetComponent<Collider>());

        var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        canopy.name = "Canopy";
        canopy.transform.SetParent(tree.transform, false);
        canopy.transform.localPosition = new Vector3(0f, 3.1f, 0f);
        canopy.transform.localScale = new Vector3(2.4f, 2.0f, 2.4f);
        canopy.GetComponent<Renderer>().sharedMaterial = leafMat;
        UnityEngine.Object.DestroyImmediate(canopy.GetComponent<Collider>());
    }

    private static Material CreateMat(string name, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        return new Material(shader) { name = name, color = color };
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


