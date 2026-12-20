using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Player;
using LeftBehind.Runtime;
using LeftBehind.Simulation;

public static class VerifyCollisionAndInteract
{
    private const string ScenePath = "Assets/Scenes/LB_Bongdam_Blockout.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("VerifyCollisionAndInteract failed: " + msg);
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var session = UnityEngine.Object.FindFirstObjectByType<GameSession>();
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerAdapter>();
        var bldg = GameObject.Find("Building_202_Prototype");
        var door2F = GameObject.Find("RoomDoor_2F")?.GetComponent<RoomDoorAdapter>();
        var diary = GameObject.Find("MomsDiary")?.GetComponent<QuestItemAdapter>();

        Check(session != null && player != null && bldg != null && door2F != null && diary != null,
            "core 202동 scene objects present");

        session.overrideSaveDirectory = Path.Combine(Path.GetTempPath(), "lb_col_verify_" + Guid.NewGuid().ToString("N"));
        session.EnsureInitialized();
        session.EnsureDefaultContent();
        player.EnsureVisualFallback();
        player.EnsureInteractionFilter();
        Physics.SyncTransforms();

        // Register scene interactables manually (batchmode doesn't invoke Start()).
        var allInteractables = UnityEngine.Object.FindObjectsByType<InteractableAdapterBase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var it in allInteractables)
        {
            it.session = session;
            session.Interaction.Register(it);
        }

        // Ensure door colliders are initialized for batchmode.
        var doorPanel = door2F.transform.Find("RoomDoor_2F_Panel")?.gameObject;
        Check(doorPanel != null && doorPanel.GetComponent<Collider>() != null, "RoomDoor_2F_Panel collider exists");

        // Local 202동 origin
        Vector3 o = bldg.transform.position;
        float floor2Y = 3.2f;
        float footOffset = player.GetComponent<MeshRenderer>() != null && player.GetComponent<MeshRenderer>().enabled ? 1.0f : 0f;

        // 1. Horizontal wall blocking (West wall at local x = -4.0): run + jump + diagonal must not tunnel.
        Vector3 start2F = new Vector3(o.x - 1.5f, o.y + floor2Y + footOffset, o.z - 0.5f);
        Vector3 tryWest = new Vector3(o.x - 6.0f, start2F.y, o.z - 0.5f);
        Vector3 afterWest = player.ResolveHorizontalMove(start2F, tryWest);
        Check(afterWest.x > o.x - 4.0f + 0.1f, $"West wall blocked horizontal run (x={afterWest.x:F2}, wall={o.x - 4.0f:F2})");

        // Diagonal slide along West wall toward North
        Vector3 tryDiag = new Vector3(o.x - 6.0f, start2F.y, o.z + 1.5f);
        Vector3 afterDiag = player.ResolveHorizontalMove(start2F, tryDiag);
        Check(afterDiag.x > o.x - 4.0f + 0.1f && afterDiag.z > start2F.z + 0.5f,
            $"Diagonal move slid along West wall (x={afterDiag.x:F2}, z={afterDiag.z:F2})");

        // Jump height still blocked by West wall (no hopping through wall).
        Vector3 jumpPos = new Vector3(start2F.x, start2F.y + 0.9f, start2F.z);
        Vector3 afterJumpWest = player.ResolveHorizontalMove(jumpPos, new Vector3(o.x - 6.0f, jumpPos.y, start2F.z));
        Check(afterJumpWest.x > o.x - 4.0f + 0.1f, $"Wall blocked mid-jump movement (x={afterJumpWest.x:F2})");

        // 2. Parapet blocking (South parapet at local z = -4.0).
        Vector3 startNearSouth = new Vector3(o.x, o.y + floor2Y + footOffset, o.z - 2.0f);
        Vector3 afterSouth = player.ResolveHorizontalMove(startNearSouth, new Vector3(o.x, startNearSouth.y, o.z - 6.0f));
        Check(afterSouth.z > o.z - 4.0f + 0.1f, $"South parapet blocked movement (z={afterSouth.z:F2})");

        // 3. Door closed blocks both directions; open passes both directions; closing at threshold pushes player out.
        Vector3 insideDoor = new Vector3(o.x + 2.8f, o.y + floor2Y + footOffset, o.z - 2.15f);
        Vector3 outsideDoor = new Vector3(o.x + 5.2f, o.y + floor2Y + footOffset, o.z - 2.15f);

        door2F.isOpen = false;
        doorPanel.GetComponent<Collider>().enabled = true;
        Physics.SyncTransforms();

        Vector3 blockedOut = player.ResolveHorizontalMove(insideDoor, outsideDoor);
        Check(blockedOut.x < o.x + 4.0f, $"Closed door blocked exit (x={blockedOut.x:F2})");
        Vector3 blockedIn = player.ResolveHorizontalMove(outsideDoor, insideDoor);
        Check(blockedIn.x > o.x + 4.0f, $"Closed door blocked entry (x={blockedIn.x:F2})");

        // Open door via E interaction -> both directions pass
        // Initialize door internal state by calling Start-equivalent via reflection? Simpler: toggle via TryInteract directly.
        var startMethod = typeof(RoomDoorAdapter).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        startMethod?.Invoke(door2F, null);
        Check(door2F.TryInteract("player") && door2F.isOpen, "door opened via TryInteract");
        Physics.SyncTransforms();

        Vector3 passedOut = player.ResolveHorizontalMove(insideDoor, outsideDoor);
        Check(passedOut.x > o.x + 4.5f, $"Open door allowed exit (x={passedOut.x:F2})");
        Vector3 passedIn = player.ResolveHorizontalMove(outsideDoor, insideDoor);
        Check(passedIn.x < o.x + 3.5f, $"Open door allowed entry (x={passedIn.x:F2})");

        // Close door while standing directly on threshold -> player pushed out safely
        Vector3 onThreshold = new Vector3(o.x + 4.02f, o.y + floor2Y + footOffset, o.z - 2.15f);
        session.Player.Teleport(new Vec3(onThreshold.x, onThreshold.y, onThreshold.z), 0f);
        player.transform.position = onThreshold;
        Check(door2F.TryInteract("player") && !door2F.isOpen, "door closed at threshold");
        Physics.SyncTransforms();
        float distFromDoorX = Mathf.Abs(session.Player.Position.x - (o.x + 4.0f));
        Check(distFromDoorX > 0.35f, $"Player pushed out of closed door threshold (dx={distFromDoorX:F2})");

        // 4. Interaction blocked through Wall_West & across floors.
        var wallProbeGo = new GameObject("Probe_BehindWall");
        wallProbeGo.transform.position = new Vector3(o.x - 4.7f, o.y + floor2Y + 0.5f, o.z);
        var wallProbe = wallProbeGo.AddComponent<PickupAdapter>();
        wallProbe.session = session;
        wallProbe.targetId = "probe_behind_wall";
        wallProbe.itemId = "ScrapWood";
        wallProbe.count = 1;
        session.Interaction.Register(wallProbe);

        Vec3 insideNearWest = new Vec3(o.x - 3.2f, o.y + floor2Y + footOffset, o.z);
        Check(!player.CanReachTarget(insideNearWest, wallProbe), "Through-wall E interaction blocked");

        var floorProbeGo = new GameObject("Probe_LowerFloor");
        floorProbeGo.transform.position = new Vector3(o.x, o.y + 0.5f, o.z);
        var floorProbe = floorProbeGo.AddComponent<PickupAdapter>();
        floorProbe.session = session;
        floorProbe.targetId = "probe_lower_floor";
        floorProbe.itemId = "Rice";
        floorProbe.count = 1;
        session.Interaction.Register(floorProbe);

        Vec3 aboveOn2F = new Vec3(o.x, o.y + floor2Y + footOffset, o.z);
        Check(!player.CanReachTarget(aboveOn2F, floorProbe), "Cross-floor E interaction blocked");

        // Closed door itself IS still interactable.
        Vec3 inFrontOfDoor = new Vec3(o.x + 3.0f, o.y + floor2Y + footOffset, o.z - 2.15f);
        Check(player.CanReachTarget(inFrontOfDoor, door2F), "Closed door itself remains reachable via E");

        UnityEngine.Object.DestroyImmediate(wallProbeGo);
        UnityEngine.Object.DestroyImmediate(floorProbeGo);

        // 5. Diary quest pickup still works on 2F.
        Vec3 nearDiary = new Vec3(diary.transform.position.x, o.y + floor2Y + footOffset, diary.transform.position.z - 0.5f);
        Check(player.CanReachTarget(nearDiary, diary), "MomsDiary reachable on 2F");
        Check(diary.TryInteract("player"), "MomsDiary picked up");
        bool diaryDone = false;
        foreach (var q in session.Quests.CaptureQuests())
            if (q.questId == "q_moms_diary" && q.status == QuestStatus.Completed) diaryDone = true;
        Check(diaryDone, "q_moms_diary completed");

        // 6. Verify stair climbability with horizontal collision check (1F->2F->3F->4F->1F ground heights).
        Check(CheckStairHeight(player, o.x + 7.9f, o.z + 0.25f, 0.0f + footOffset, out float h1) && h1 > 0.5f && h1 < 1.2f,
            $"1F lower stair slope walkable (h={h1:F2})");
        Check(CheckStairHeight(player, o.x + 5.3f, o.z + 0.25f, 2.4f + footOffset, out float h2) && h2 > 1.8f && h2 < 2.9f,
            $"1->2F upper stair slope walkable (h={h2:F2})");

        // 7. Verify all 5 doors: full open -> stand on original closed threshold (center & both sides) -> close -> full close rotation -> NO OverlapCapsule.
        string[] doorIds = { "RoomDoor_1F", "RoomDoor_2F", "RoomDoor_3F", "RoomDoor_4F", "FrontDoor_1F" };
        var startFn = typeof(RoomDoorAdapter).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (var dId in doorIds)
        {
            var d = GameObject.Find(dId)?.GetComponent<RoomDoorAdapter>();
            Check(d != null, $"Door {dId} present");
            startFn?.Invoke(d, null);
            d.isOpen = false;
            d.ApplyImmediate();

            var panelCol = d.pivot.GetComponentInChildren<Collider>(true);
            Check(panelCol != null, $"Door {dId} panel collider present");
            Vector3 closedCenter = panelCol.bounds.center;
            float floorY = d.transform.position.y;
            Vector3[] testOffsets = { Vector3.zero, new Vector3(0.1f, 0f, 0f), new Vector3(-0.1f, 0f, 0f), new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0f, -0.1f) };

            foreach (var off in testOffsets)
            {
                // Open completely
                d.isOpen = false;
                d.ApplyImmediate();
                Check(d.TryInteract("player") && d.isOpen, $"{dId} opened");
                d.ApplyImmediate();

                // Stand on original closed doorway threshold
                Vector3 thresholdPos = new Vector3(closedCenter.x + off.x, floorY + footOffset, closedCenter.z + off.z);
                session.Player.Teleport(new Vec3(thresholdPos.x, thresholdPos.y, thresholdPos.z), 0f);
                player.transform.position = thresholdPos;
                Physics.SyncTransforms();

                // Close via E interaction, then snap to final closed rotation and check OverlapCapsule
                Check(d.TryInteract("player") && !d.isOpen, $"{dId} closed");
                d.ApplyImmediate();

                Vector3 finalPos = new Vector3(session.Player.Position.x, session.Player.Position.y, session.Player.Position.z);
                float pfY = finalPos.y - footOffset;
                Vector3 capP1 = new Vector3(finalPos.x, pfY + player.collisionRadius + 0.30f, finalPos.z);
                Vector3 capP2 = new Vector3(finalPos.x, pfY + Mathf.Max(player.collisionRadius + 0.45f, player.collisionHeight - player.collisionRadius), finalPos.z);
                Collider[] overlaps = Physics.OverlapCapsule(capP1, capP2, player.collisionRadius, ~0, QueryTriggerInteraction.Ignore);
                bool hitPanel = false;
                foreach (var ov in overlaps)
                    if (ov == panelCol) hitPanel = true;
                Check(!hitPanel, $"{dId} final closed pose must not overlap player (offset={off}, final={finalPos}, center={closedCenter})");
            }
        }

        Debug.Log("COLLISION AND INTERACT PASS " + Application.unityVersion);
    }

    private static bool CheckStairHeight(PlayerAdapter player, float x, float z, float startY, out float outY)
    {
        var startPos = new Vector3(x, startY, z);
        var next = player.ResolveHorizontalMove(startPos, new Vector3(x, startY, z + 0.2f));
        // Confirm stair area is NOT blocked horizontally.
        if (Mathf.Abs(next.z - (z + 0.2f)) > 0.05f)
        {
            outY = -1f;
            return false;
        }
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, startY + 0.85f, z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
        outY = -1f;
        foreach (var h in hits)
        {
            if (h.collider != null && h.collider.gameObject.name.Contains("_Ramp") && h.point.y > outY)
                outY = h.point.y;
        }
        return outY > -0.5f;
    }
}
