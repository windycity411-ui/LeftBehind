using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using LeftBehind.Player;
using LeftBehind.Runtime;
using LeftBehind.Simulation;

public static class VerifySaveSafety
{
    private const string ScenePath = "Assets/Scenes/LB_Bongdam_Blockout.unity";

    private static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("VerifySaveSafety failed: " + msg);
    }

    public static void Run()
    {
        string saveDir = Path.Combine(Path.GetTempPath(), "lb_save_safety_" + Guid.NewGuid().ToString("N"));
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var s = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerAdapter>();
            var bldg = GameObject.Find("Building_202_Prototype");
            var diary = GameObject.Find("MomsDiary")?.GetComponent<QuestItemAdapter>();
            var wood = GameObject.Find("Pickup_ScrapWood")?.GetComponent<PickupAdapter>();
            Check(s != null && player != null && bldg != null && diary != null && wood != null, "scene objects present");

            s.mapName = "SaveSafety_Slot";
            s.overrideSaveDirectory = saveDir;
            s.EnsureInitialized();
            s.EnsureDefaultContent();
            player.EnsureVisualFallback();
            player.EnsureInteractionFilter();
            Physics.SyncTransforms();

            Vector3 o = bldg.transform.position;
            float footOffset = player.GetComponent<MeshRenderer>() != null && player.GetComponent<MeshRenderer>().enabled ? 1.0f : 0f;

            // 1. Save BEFORE diary pickup (for same-scene rewind check).
            Vector3 beforeDiaryPos = new Vector3(o.x, o.y + 3.2f + footOffset, o.z - 0.5f);
            s.Player.Teleport(new Vec3(beforeDiaryPos.x, beforeDiaryPos.y, beforeDiaryPos.z), 45f);
            Check(s.SaveGame(), "save before diary");
            string beforeDiaryJson = File.ReadAllText(s.SaveStorage.GetSlotPath(s.mapName));

            // 2. Pick up diary + partially loot ScrapWood (simulate remaining stock via consumed/remaining).
            Check(diary.TryInteract("player"), "pick up MomsDiary");
            Check(!diary.gameObject.activeSelf, "diary hidden after pickup");
            s.SetPickupRemaining(wood.TargetId, 2);

            // 3. Test save & full scene reload across floors 1F, 2F, 3F, 4F, and right in front of 2F door.
            float[] testHeights = { 0.0f, 3.2f, 6.4f, 9.6f };
            for (int i = 0; i < testHeights.Length; ++i)
            {
                float fy = testHeights[i];
                Vector3 pos = new Vector3(o.x + 1.0f, o.y + fy + footOffset, o.z - 0.5f);
                s.Player.Teleport(new Vec3(pos.x, pos.y, pos.z), 90f);
                Check(s.SaveGame(), $"save on {i + 1}F");

                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var s2 = UnityEngine.Object.FindFirstObjectByType<GameSession>();
                var p2 = UnityEngine.Object.FindFirstObjectByType<PlayerAdapter>();
                var d2 = GameObject.Find("MomsDiary")?.GetComponent<QuestItemAdapter>();
                s2.mapName = "SaveSafety_Slot";
                s2.overrideSaveDirectory = saveDir;
                s2.EnsureInitialized();
                p2.EnsureVisualFallback();
                Physics.SyncTransforms();

                Check(s2.LoadGame(out bool bak) && !bak, $"reload on {i + 1}F");
                Check(Mathf.Abs(s2.Player.Position.y - pos.y) < 0.05f, $"{i + 1}F height persisted ({s2.Player.Position.y:F2} vs {pos.y:F2})");
                Check(Mathf.Abs(s2.Player.Position.x - pos.x) < 0.05f, $"{i + 1}F X persisted");
                Check(s2.Interaction.IsConsumed(diary.TargetId) && !d2.gameObject.activeSelf, $"{i + 1}F diary stays consumed & hidden");
                Check(s2.GetPickupRemaining(wood.TargetId, -1) == 2, $"{i + 1}F pickup remaining preserved");

                bool diaryDone = false;
                foreach (var q in s2.Quests.CaptureQuests())
                    if (q.questId == "q_moms_diary" && q.status == QuestStatus.Completed) diaryDone = true;
                Check(diaryDone, $"{i + 1}F diary quest stays completed");

                s = s2;
                player = p2;
                diary = d2;
            }

            // 4. Same-scene rewind: write pre-diary save into slot and reload -> diary becomes visible again.
            string primaryPath = s.SaveStorage.GetSlotPath(s.mapName);
            File.WriteAllText(primaryPath, beforeDiaryJson);
            Check(s.LoadGame(out _), "rewind to before-diary save");
            Check(!s.Interaction.IsConsumed(diary.TargetId) && diary.gameObject.activeSelf, "diary restored visible on rewind");

            // 5. Overlap recovery: save inside West wall & inside closed RoomDoor_2F -> load pushes safely onto 2F.
            Vector3 insideWall = new Vector3(o.x - 4.0f, o.y + 3.2f + footOffset, o.z);
            s.Player.Teleport(new Vec3(insideWall.x, insideWall.y, insideWall.z), 0f);
            Check(s.SaveGame(), "save inside West wall");
            Check(s.LoadGame(out _), "load from West wall");
            Check(Mathf.Abs(s.Player.Position.y - (o.y + 3.2f + footOffset)) < 0.3f, "West wall recovery stays on 2F");
            Check(Mathf.Abs(s.Player.Position.x - insideWall.x) > 0.25f, "West wall recovery moved player out of wall");

            var door2F = GameObject.Find("RoomDoor_2F")?.GetComponent<RoomDoorAdapter>();
            var doorPanel = door2F?.transform.Find("RoomDoor_2F_Panel")?.GetComponent<Collider>();
            if (doorPanel != null) doorPanel.enabled = true;
            Physics.SyncTransforms();

            Vector3 insideDoor = new Vector3(o.x + 4.0f, o.y + 3.2f + footOffset, o.z - 2.15f);
            s.Player.Teleport(new Vec3(insideDoor.x, insideDoor.y, insideDoor.z), 0f);
            Check(s.SaveGame(), "save inside closed door");
            Check(s.LoadGame(out _), "load from closed door");
            Check(Mathf.Abs(s.Player.Position.y - (o.y + 3.2f + footOffset)) < 0.3f, "Closed door recovery stays on 2F");
            Check(Mathf.Abs(s.Player.Position.x - insideDoor.x) > 0.25f, "Closed door recovery moved player out of door");

            // 6. Corrupted primary slot recovers cleanly from .bak backup (never modifying real saves).
            Check(s.SaveGame(), "save clean backup snapshot");
            File.WriteAllText(primaryPath, "{CORRUPTED");
            Check(s.LoadGame(out bool usedBak) && usedBak, "recovered from backup on corrupted primary");

            Debug.Log("SAVE SAFETY PASS " + Application.unityVersion);
        }
        finally
        {
            if (Directory.Exists(saveDir))
                Directory.Delete(saveDir, true);
        }
    }
}
