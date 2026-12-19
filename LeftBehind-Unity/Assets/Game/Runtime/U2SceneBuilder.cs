using UnityEngine;
using LeftBehind.Core;
using LeftBehind.World;

namespace LeftBehind.Runtime
{
    public static class U2SceneBuilder
    {
        public static GameSession BuildPlaytestObjects(bool seedStarterData = true)
        {
            // Ground & Light
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Session & HUD
            var sessionGo = new GameObject("GameSession");
            var session = sessionGo.AddComponent<GameSession>();
            session.mapName = "LB_Bongdam_Blockout";
            session.EnsureInitialized();

            var hud = sessionGo.AddComponent<BasicHudOverlay>();
            hud.session = session;

            // Player + Camera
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

            // Props
            CreatePickup(session, "Pickup_ScrapWood", "ScrapWood", 6, new Vector3(2.2f, 0.5f, 2f), new Color(0.55f, 0.35f, 0.2f));
            CreatePickup(session, "Pickup_Rice", "Rice", 4, new Vector3(-2.0f, 0.5f, 2f), new Color(0.9f, 0.9f, 0.75f));
            CreateProp<LockerAdapter>(session, "HomeLocker", new Vector3(3.5f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 0.8f), new Color(0.3f, 0.4f, 0.55f));
            CreateProp<CropPlotAdapter>(session, "CropPlot_01", new Vector3(0f, 0.15f, 4.0f), new Vector3(1.5f, 0.3f, 1.5f), new Color(0.35f, 0.22f, 0.1f));
            CreateProp<WorkbenchAdapter>(session, "Workbench", new Vector3(-3.0f, 0.5f, 0f), new Vector3(1.4f, 1.0f, 0.8f), new Color(0.6f, 0.45f, 0.25f));
            CreateProp<CooktopAdapter>(session, "Cooktop", new Vector3(-3.0f, 0.4f, -2.5f), new Vector3(1.0f, 0.8f, 0.8f), new Color(0.75f, 0.3f, 0.2f));
            CreateProp<GeneratorAdapter>(session, "Generator_Main", new Vector3(3.5f, 0.5f, -2.5f), new Vector3(1.0f, 0.9f, 0.7f), new Color(0.25f, 0.5f, 0.3f));
            var powerSwitch = CreateProp<PowerSwitchAdapter>(session, "PowerSwitch_Lobby", new Vector3(-1.8f, 1.0f, -14f), new Vector3(0.5f, 0.8f, 0.3f), new Color(0.85f, 0.75f, 0.2f));
            powerSwitch.regionId = "lobby";

            // U3: Temporary building entrance, floor/home travel portals (Lobby <-> 202 <-> Outside).
            var toLobby = CreateProp<DoorPortalAdapter>(session, "Portal_ToLobby", new Vector3(0f, 1.0f, -4.5f), new Vector3(1.2f, 2.0f, 0.3f), new Color(0.2f, 0.45f, 0.75f));
            toLobby.label = "로비 진입";
            toLobby.destination = new Vector3(0f, 1f, -14f);
            toLobby.targetHomeWay = HomeEntrance.Lobby;

            var to202 = CreateProp<DoorPortalAdapter>(session, "Portal_To202", new Vector3(0f, 1.0f, -16.5f), new Vector3(1.2f, 2.0f, 0.3f), new Color(0.45f, 0.35f, 0.75f));
            to202.label = "202호 이동 (2층)";
            to202.destination = new Vector3(0f, 4f, -14f);
            to202.targetHomeWay = HomeEntrance.Home202;

            var toOutside = CreateProp<DoorPortalAdapter>(session, "Portal_ToOutside", new Vector3(2.2f, 1.0f, -14f), new Vector3(1.2f, 2.0f, 0.3f), new Color(0.35f, 0.65f, 0.45f));
            toOutside.label = "야외 귀환";
            toOutside.destination = new Vector3(0f, 1f, -2.5f);
            toOutside.targetHomeWay = HomeEntrance.Outside;

            var backFrom202 = CreateProp<DoorPortalAdapter>(session, "Portal_202ToOutside", new Vector3(2.2f, 4.0f, -14f), new Vector3(1.2f, 2.0f, 0.3f), new Color(0.35f, 0.65f, 0.45f));
            backFrom202.label = "야외 귀환";
            backFrom202.destination = new Vector3(0f, 1f, -2.5f);
            backFrom202.targetHomeWay = HomeEntrance.Outside;

            if (seedStarterData)
            {
                session.Skills.LearnFromRelic("Farming", "농사", 2);
                session.Skills.LearnFromRelic("Welding", "용접", 2);
                session.Skills.LearnFromRelic("Cooking", "요리", 2);
                session.Skills.LearnFromRelic("Electrical", "전기", 2);
                session.Inventory.Add(Container.Bag, "VegetableSeeds", 3);
                session.Inventory.Add(Container.Bag, "RiceSeeds", 3);
                session.Inventory.Add(Container.Bag, "Screwdriver", 1);
                session.Inventory.Add(Container.Bag, "Gasoline", 1);
            }

            return session;
        }

        private static void CreatePickup(GameSession session, string name, string itemId, int count, Vector3 pos, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.6f;
            SetColor(go, color);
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
            SetColor(go, color);
            var comp = go.AddComponent<T>();
            comp.session = session;
            comp.targetId = name;
            return comp;
        }

        private static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null)
            {
                var mat = new Material(r.sharedMaterial);
                mat.color = color;
                r.sharedMaterial = mat;
            }
        }
    }
}
