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
            DrawWorldLabels();
            var target = session.Interaction.FindBestTarget("player", session.Player.Position);
            HudSnapshot hud = session.HudModel.Build(
                session.Clock,
                session.Survival,
                session.WorldMap,
                session.Player.Position,
                target != null ? target.InteractionPrompt : string.Empty);

            GUI.Box(new Rect(12, 12, 360, 132), "LeftBehind (Unity P7~P17)");
            int year = CalendarRules.GetYear(session.Clock.Day);
            int seasonDay = CalendarRules.GetDayOfSeason(session.Clock.Day);
            string seasonLabel = FormatSeason(CalendarRules.GetSeason(session.Clock.Day));
            string regionId = session.GetCurrentRegionId();
            string powerText = session.Regions.GetPowerSourceLabel(regionId);
            string waterText = session.Regions.HasWater(regionId) ? "수도 정상" : "단수";
            string fridgeText = session.Regions.HasPower(regionId) ? "냉장 ON" : "상온";
            GUI.Label(new Rect(22, 34, 340, 20), $"{year}년차 {seasonLabel} {seasonDay}일 · {hud.TimeText} · {hud.WeatherText}");
            GUI.Label(new Rect(22, 54, 340, 20), $"{hud.ZoneText} · 포만 {hud.Hunger} · 기력 {hud.Energy} · 체온 {hud.Warmth}");
            GUI.Label(new Rect(22, 74, 340, 20), $"{session.WorldMap.CurrentHomeWay} · {powerText} · {waterText} · {fridgeText}");
            GUI.Label(new Rect(22, 92, 340, 20), $"거점 Lv.{session.Building.BaseExpansionLevel} · NPC {session.Npcs.Capture().Length} · 위기 {session.Crises.ActiveCount} · 유산 {session.Chronicle.LegacyPoints}");
            GUI.Label(new Rect(22, 110, 340, 20), string.IsNullOrEmpty(hud.InteractionPrompt) ? session.LastMessage : hud.InteractionPrompt);

            // U4: Live north-up minimap in top-right corner.
            DrawMinimap(new Rect(Screen.width - 172, 12, 160, 160), "미니맵 (N↑)");

            if (session.ShowInventoryPanel)
                DrawInventoryPanel();
            if (session.ShowCraftPanel)
                DrawCraftPanel();
            if (session.ShowCookPanel)
                DrawCookPanel();
            if (session.MapModel.IsFullMapOpen)
            {
                Rect mapRect = new Rect(Screen.width * 0.2f, Screen.height * 0.15f, Screen.width * 0.6f, Screen.height * 0.7f);
                DrawMinimap(mapRect, $"전체 지도 (M / ESC 닫기) · {MapViewModel.Attribution}");
                if (GUI.Button(new Rect(mapRect.xMax - 90, mapRect.y + 6, 80, 22), "닫기 (ESC)"))
                    session.MapModel.IsFullMapOpen = false;
            }
        }

        private void DrawMinimap(Rect rect, string title)
        {
            GUI.Box(rect, title);
            float pad = 24f;
            float innerW = rect.width - pad * 2f;
            float innerH = rect.height - pad * 2f;

            // Draw landmarks projected around player position (north-up).
            var landmarks = session.WorldMap.Landmarks;
            for (int i = 0; i < landmarks.Count; ++i)
            {
                var lm = landmarks[i];
                var pt = session.MapModel.Project(session.Player.Position, lm.Position, lm.Name);
                float px = rect.x + pad + pt.X * innerW;
                float py = rect.y + pad + (1f - pt.Y) * innerH;
                GUI.Label(new Rect(px - 24f, py - 10f, 80f, 18f), $"• {lm.Name}");
            }

            // Player marker centered.
            GUI.Label(new Rect(rect.x + rect.width * 0.5f - 8f, rect.y + rect.height * 0.5f - 10f, 20f, 20f), "▲");
        }

        private static string FormatSeason(CalendarSeason s)
        {
            switch (s)
            {
                case CalendarSeason.Summer: return "여름";
                case CalendarSeason.Autumn: return "가을";
                case CalendarSeason.Winter: return "겨울";
                default: return "봄";
            }
        }

        private void DrawWorldLabels()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            var items = FindObjectsByType<InteractableAdapterBase>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < items.Length; ++i)
            {
                var item = items[i];
                if (item == null || item.session != session)
                    continue;

                Vector3 worldPos = item.transform.position + Vector3.up * 1.15f;
                float dist = Vector3.Distance(cam.transform.position, worldPos);
                if (dist > 25f)
                    continue;

                Vector3 screen = cam.WorldToScreenPoint(worldPos);
                if (screen.z <= 0f)
                    continue;

                string label = GetKoreanLabel(item);
                float sx = screen.x - 65f;
                float sy = Screen.height - screen.y - 12f;
                GUI.Box(new Rect(sx, sy, 130f, 22f), label);
            }
        }

        private static string GetKoreanLabel(InteractableAdapterBase item)
        {
            if (item is PickupAdapter p) return $"{p.itemId} x{p.count}";
            if (item is LockerAdapter) return "거점 창고";
            if (item is CropPlotAdapter) return "텃밭";
            if (item is WorkbenchAdapter) return "작업대";
            if (item is CooktopAdapter) return "조리대 / 급수";
            if (item is GeneratorAdapter g) return $"발전기 ({g.regionId})";
            if (item is PowerSwitchAdapter sw) return $"배전반 ({sw.regionId})";
            if (item is DoorPortalAdapter d) return d.label;
            return item.TargetId;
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
            GUI.Box(new Rect(448, 120, 260, 220), "작업대 제작 — ESC 닫기");
            if (GUI.Button(new Rect(618, 124, 82, 20), "닫기 (ESC)"))
            {
                session.ShowCraftPanel = false;
                return;
            }
            float y = 148;
            foreach (var recipe in RecipeCatalog.All)
            {
                if (!recipe.IsWorkbenchCraft)
                    continue;
                if (GUI.Button(new Rect(458, y, 240, 24), $"{recipe.DisplayName} ({recipe.Id})"))
                {
                    session.Crafting.TryCraft(recipe.Id, session.Inventory, session.Skills, SkillStage.Studied, out bool ok, out _, out _);
                    session.LastMessage = ok ? $"{recipe.DisplayName} 제작 완료" : $"{recipe.DisplayName} 재료 부족/실패";
                }
                y += 26;
            }
        }

        private void DrawCookPanel()
        {
            GUI.Box(new Rect(448, 120, 260, 240), "조리대 요리 / 급수 — ESC 닫기");
            if (GUI.Button(new Rect(618, 124, 82, 20), "닫기 (ESC)"))
            {
                session.ShowCookPanel = false;
                return;
            }
            float y = 148;
            if (GUI.Button(new Rect(458, y, 240, 24), "농업용수 보충 (최대 3개)"))
            {
                string regionId = session.GetCurrentRegionId();
                if (!session.Regions.HasWater(regionId))
                {
                    session.LastMessage = "단수 상태 — 전력 또는 수도 복구 필요";
                }
                else
                {
                    int refilled = LeftBehind.Farming.CropPlotService.RefillFarmWater(session.Inventory);
                    session.LastMessage = refilled > 0 ? $"농업용수 {refilled}개 보충" : "이미 3개 이상 보유 중";
                }
            }
            y += 30;
            foreach (var recipe in RecipeCatalog.All)
            {
                if (!recipe.IsCooking)
                    continue;
                if (GUI.Button(new Rect(458, y, 240, 24), $"{recipe.DisplayName} ({recipe.Id})"))
                {
                    session.Crafting.TryCook(recipe.Id, session.Inventory, session.Skills, out bool ok, out _, out _);
                    session.LastMessage = ok ? $"{recipe.DisplayName} 요리 완료" : $"{recipe.DisplayName} 재료 부족/실패";
                }
                y += 26;
            }
        }
    }
}
