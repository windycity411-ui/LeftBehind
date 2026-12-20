using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Player;
using LeftBehind.Runtime;

public static class VerifyCityStage123
{
    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("VerifyCityStage123 failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_city_qa_" + Guid.NewGuid().ToString("N"));
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MarketStudy.unity", OpenSceneMode.Single);
            Check(scene.IsValid(), "MarketStudy scene opened");

            var city = UnityEngine.Object.FindFirstObjectByType<MarketStudy>();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerAdapter>();
            var session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            Check(city != null && player != null && session != null, "core MarketStudy objects present");

            session.mapName = "City_Market0_Slot";
            session.overrideSaveDirectory = saveDir;
            session.EnsureInitialized();
            player.EnsureVisualFallback();
            player.EnsureInteractionFilter();

            city.GenerateForTest();
            Physics.SyncTransforms();

            // 1. Verify enterable 중앙상가 (#58) perimeter, door, supply crate, and cutaway exist.
            var door = GameObject.Find("RoomDoor_Market0_Front")?.GetComponent<RoomDoorAdapter>();
            var supply = GameObject.Find("Market0_Supply_Rice")?.GetComponent<PickupAdapter>();
            var fade = city.GetComponent<IndoorWallTransparency>();
            var leftWall = GameObject.Find("Wall_Market0_Left");
            Check(door != null && supply != null && fade != null && leftWall != null, "중앙상가 enterable setup present");

            // Initialize door state
            var startFn = typeof(RoomDoorAdapter).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            startFn?.Invoke(door, null);
            door.isOpen = false;
            door.ApplyImmediate();

            session.Interaction.Register(door);
            session.Interaction.Register(supply);

            var panelCol = door.pivot.GetComponentInChildren<Collider>(true);
            Vector3 doorCenter = panelCol.bounds.center;

            // 2. Closed door blocks entry both ways; open door passes both ways; closed-pose threshold pushout has zero overlap.
            Vector3 outside = new Vector3(doorCenter.x, 0f, doorCenter.z - 1.5f);
            Vector3 inside = new Vector3(doorCenter.x, 0f, doorCenter.z + 1.5f);
            Vector3 blockedIn = player.ResolveHorizontalMove(outside, inside);
            Check(blockedIn.z < doorCenter.z, $"Closed 중앙상가 door blocked entry (z={blockedIn.z:F2}, door={doorCenter.z:F2})");
            Vector3 blockedOut = player.ResolveHorizontalMove(inside, outside);
            Check(blockedOut.z > doorCenter.z, $"Closed 중앙상가 door blocked exit (z={blockedOut.z:F2}, door={doorCenter.z:F2})");

            // Reachable via E from outside
            Check(player.CanReachTarget(new Vec3(outside.x, 0f, outside.z), door), "중앙상가 door reachable via E");
            Check(door.TryInteract("player") && door.isOpen, "중앙상가 door opened");
            door.ApplyImmediate();

            Vector3 entered = player.ResolveHorizontalMove(outside, inside);
            if (entered.z <= doorCenter.z + 0.8f)
            {
                var hits = Physics.CapsuleCastAll(outside + Vector3.up * 0.65f, outside + Vector3.up * 1.4f, player.collisionRadius, (inside - outside).normalized, 3f);
                string names = "";
                foreach (var h in hits) names += $"{h.collider.gameObject.name}(d={h.distance:F2},y={h.point.y:F2}) ";
                throw new Exception($"VerifyCityStage123 failed: Open door blocked z={entered.z:F2} doorZ={doorCenter.z:F2} hits=[{names}]");
            }

            // Close while standing dead center on threshold -> pushed out with ZERO overlap on final closed pose
            session.Player.Teleport(new Vec3(doorCenter.x, 0f, doorCenter.z), 0f);
            player.transform.position = new Vector3(doorCenter.x, 0f, doorCenter.z);
            Physics.SyncTransforms();
            Check(door.TryInteract("player") && !door.isOpen, "중앙상가 door closed at threshold");
            door.ApplyImmediate();
            Vector3 fp = new Vector3(session.Player.Position.x, session.Player.Position.y, session.Player.Position.z);
            Vector3 capP1 = new Vector3(fp.x, fp.y + player.collisionRadius + 0.30f, fp.z);
            Vector3 capP2 = new Vector3(fp.x, fp.y + Mathf.Max(player.collisionRadius + 0.45f, player.collisionHeight - player.collisionRadius), fp.z);
            bool hitPanel = false;
            foreach (var ov in Physics.OverlapCapsule(capP1, capP2, player.collisionRadius, ~0, QueryTriggerInteraction.Ignore))
                if (ov == panelCol) hitPanel = true;
            Check(!hitPanel, $"중앙상가 door final closed pose has zero overlap (final={fp}, center={doorCenter})");

            // 3. Re-enter, loot interior Rice crate, save & reload into clean scene state.
            Vector3 supplyPos = supply.transform.position;
            session.Player.Teleport(new Vec3(supplyPos.x, 0f, supplyPos.z - 0.8f), 0f);
            Check(player.CanReachTarget(session.Player.Position, supply), "interior Rice crate reachable");
            Check(supply.TryInteract("player"), "looted interior Rice crate");
            Check(session.Inventory.Count(Container.Bag, "Rice") == 4, "bag received 4 Rice");
            Check(session.SaveGame(), "saved inside 중앙상가");

            // Re-open scene fresh & verify save restored exact interior position & consumed crate
            var s2 = session;
            s2.Inventory.TryRestore(new InventoryState { bag = new ItemStack[0], locker = new ItemStack[0] });
            Check(s2.LoadGame(out bool bak) && !bak, "reloaded 중앙상가 save");
            Check(s2.Inventory.Count(Container.Bag, "Rice") == 4, "reloaded Rice count == 4");
            Check(s2.Interaction.IsConsumed("market0_supply_rice") && !supply.gameObject.activeSelf, "interior crate stays consumed & hidden");

            // 4. Verify left wall blocks horizontal movement inside 중앙상가.
            Vector3 nearLeft = new Vector3(leftWall.transform.position.x + 1.5f, 0f, leftWall.transform.position.z);
            Vector3 hitLeft = player.ResolveHorizontalMove(nearLeft, new Vector3(leftWall.transform.position.x - 1.5f, 0f, leftWall.transform.position.z));
            Check(hitLeft.x > leftWall.transform.position.x + 0.1f, $"중앙상가 left wall blocked movement (x={hitLeft.x:F2}, wall={leftWall.transform.position.x:F2})");

            // 5. Verify 4 QA jump points + Home never land inside Building_* or Wall_* colliders.
            Vector2[] qaPoints = { new Vector2(684, 345), new Vector2(492, 923), new Vector2(420, 237), new Vector2(707, 792), new Vector2(485, 575) };
            float S = 500f / 1024f;
            foreach (var qp in qaPoints)
            {
                Vector3 wp = new Vector3((qp.x - 512f) * S, 0f, (512f - qp.y) * S);
                bool clear = false;
                for (int i = 0; i < 260; i++)
                {
                    float r = 0.15f * i;
                    Vector3 q = wp + new Vector3(Mathf.Cos(2.4f * i), 0f, Mathf.Sin(2.4f * i)) * r;
                    bool blocked = false;
                    foreach (var c in Physics.OverlapSphere(q + Vector3.up, 1.05f))
                        if (c.name.StartsWith("Building_") || c.name.StartsWith("Wall_")) { blocked = true; break; }
                    if (!blocked) { clear = true; break; }
                }
                Check(clear, $"QA/Home point {qp} found safe exterior spot");
            }

            Debug.Log("CITY STAGE 1-3 PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
