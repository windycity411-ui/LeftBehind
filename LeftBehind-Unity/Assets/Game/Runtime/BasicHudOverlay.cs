using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Crafting;
using LeftBehind.Skills;
using LeftBehind.UI;

namespace LeftBehind.Runtime
{
    public sealed class BasicHudOverlay : MonoBehaviour
    {
        public GameSession session;

        private void OnGUI()
        {
            if (session == null)
                return;

            session.EnsureInitialized();
            var target = session.Interaction.FindBestTarget("player", session.Player.Position);
            HudSnapshot hud = session.HudModel.Build(
                session.Clock,
                session.Survival,
                session.WorldMap,
                session.Player.Position,
                target != null ? target.InteractionPrompt : string.Empty);

            GUI.Box(new Rect(12, 12, 340, 96), "LeftBehind (Unity U2)");
            GUI.Label(new Rect(22, 34, 320, 20), $"{hud.TimeText} · {hud.WeatherText} · {hud.ZoneText}");
            GUI.Label(new Rect(22, 54, 320, 20), $"포만 {hud.Hunger} · 기력 {hud.Energy} · 체온 {hud.Warmth} · 난이도 +{hud.DifficultyPenalty}");
            GUI.Label(new Rect(22, 74, 320, 20), string.IsNullOrEmpty(hud.InteractionPrompt) ? session.LastMessage : hud.InteractionPrompt);

            if (session.ShowInventoryPanel)
                DrawInventoryPanel();
            if (session.ShowCraftPanel)
                DrawCraftPanel();
            if (session.MapModel.IsFullMapOpen)
            {
                Rect mapRect = new Rect(Screen.width * 0.2f, Screen.height * 0.15f, Screen.width * 0.6f, Screen.height * 0.7f);
                GUI.Box(mapRect, $"전체 지도 (M / ESC 닫기) · {MapViewModel.Attribution}");
                if (GUI.Button(new Rect(mapRect.xMax - 90, mapRect.y + 6, 80, 22), "닫기 (ESC)"))
                    session.MapModel.IsFullMapOpen = false;
            }
        }

        private void DrawInventoryPanel()
        {
            InventoryState state = session.Inventory.Capture();
            GUI.Box(new Rect(12, 120, 420, 320), "가방(12) / 창고(24) — Tab / ESC 닫기");
            if (GUI.Button(new Rect(342, 124, 82, 20), "닫기 (ESC)"))
            {
                session.ShowInventoryPanel = false;
                return;
            }

            float y = 148;
            for (int i = 0; i < state.bag.Length; ++i)
            {
                ItemStack row = state.bag[i];
                GUI.Label(new Rect(22, y, 130, 20), $"{row.itemId} x{row.count}");
                if (GUI.Button(new Rect(154, y, 42, 20), "1→"))
                    session.Inventory.TryTransfer(Container.Bag, i, row, TransferMode.Single);
                if (GUI.Button(new Rect(198, y, 42, 20), "전→"))
                    session.Inventory.TryTransfer(Container.Bag, i, row, TransferMode.Stack);
                y += 22;
            }

            float ly = 148;
            for (int i = 0; i < state.locker.Length; ++i)
            {
                ItemStack row = state.locker[i];
                GUI.Label(new Rect(252, ly, 100, 20), $"{row.itemId} x{row.count}");
                if (GUI.Button(new Rect(352, ly, 36, 20), "←1"))
                    session.Inventory.TryTransfer(Container.Locker, i, row, TransferMode.Single);
                if (GUI.Button(new Rect(390, ly, 36, 20), "←전"))
                    session.Inventory.TryTransfer(Container.Locker, i, row, TransferMode.Stack);
                ly += 22;
            }
        }

        private void DrawCraftPanel()
        {
            GUI.Box(new Rect(448, 120, 260, 290), "제작 / 요리 — ESC 닫기");
            if (GUI.Button(new Rect(618, 124, 82, 20), "닫기 (ESC)"))
            {
                session.ShowCraftPanel = false;
                return;
            }
            float y = 148;
            foreach (var recipe in RecipeCatalog.All)
            {
                if (GUI.Button(new Rect(458, y, 240, 24), $"{recipe.DisplayName} ({recipe.Id})"))
                {
                    bool ok;
                    if (recipe.IsWorkbenchCraft)
                        session.Crafting.TryCraft(recipe.Id, session.Inventory, session.Skills, SkillStage.Studied, out ok, out _, out _);
                    else
                        session.Crafting.TryCook(recipe.Id, session.Inventory, session.Skills, out ok, out _, out _);
                    session.LastMessage = ok ? $"{recipe.DisplayName} 완료" : $"{recipe.DisplayName} 조건 부족/실패";
                }
                y += 26;
            }
        }
    }
}
