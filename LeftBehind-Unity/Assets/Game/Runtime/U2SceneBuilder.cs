using UnityEngine;
using LeftBehind.Core;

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
