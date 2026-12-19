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
        private readonly BongdamMinimapRenderer _minimap = new BongdamMinimapRenderer();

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
            GUI.Label(new Rect(22, 74, 340, 20), $"{FormatHomeWay(session.WorldMap.CurrentHomeWay)} · {powerText} · {waterText} · {fridgeText}");
            GUI.Label(new Rect(22, 92, 340, 20), $"거점 Lv.{session.Building.BaseExpansionLevel} · NPC {session.Npcs.Capture().Length} · 위기 {session.Crises.ActiveCount} · 유산 {session.Chronicle.LegacyPoints}");
            GUI.Label(new Rect(22, 110, 340, 20), string.IsNullOrEmpty(hud.InteractionPrompt) ? session.LastMessage : hud.InteractionPrompt);

            // U4: Live north-up minimap in top-right corner with OSM roads & buildings.
            DrawMinimap(new Rect(Screen.width - 212, 12, 200, 200), "봉담 미니맵 (N↑)", isFullMap: false);

            if (session.ShowInventoryPanel)
                DrawInventoryPanel();
            if (session.ShowCraftPanel)
                DrawCraftPanel();
            if (session.ShowCookPanel)
                DrawCookPanel();
            if (session.ShowFeaturePanel)
                DrawFeaturePanel();
            if (GUI.Button(new Rect(12, 150, 180, 24), "생활·마을·탐사 메뉴 (L)"))
                session.ShowFeaturePanel = !session.ShowFeaturePanel;
            if (session.MapModel.IsFullMapOpen)
            {
                Rect mapRect = new Rect(Screen.width * 0.15f, Screen.height * 0.1f, Screen.width * 0.7f, Screen.height * 0.8f);
                DrawMinimap(mapRect, $"봉담 전체 지도 (M / ESC 닫기) · {MapViewModel.Attribution}", isFullMap: true);
                if (GUI.Button(new Rect(mapRect.xMax - 90, mapRect.y + 4, 82, 20), "닫기 (ESC)"))
                    session.MapModel.IsFullMapOpen = false;
                if (GUI.Button(new Rect(mapRect.x + 8, mapRect.y + 4, 28, 20), "+"))
                    session.MapModel.SetZoom(session.MapModel.ZoomMeters * 0.75f);
                if (GUI.Button(new Rect(mapRect.x + 40, mapRect.y + 4, 28, 20), "-"))
                    session.MapModel.SetZoom(session.MapModel.ZoomMeters * 1.33f);
            }
        }

        private void DrawMinimap(Rect rect, string title, bool isFullMap)
        {
            GUI.Box(rect, title);
            float pad = 26f;
            Rect view = new Rect(rect.x + 6f, rect.y + pad, rect.width - 12f, rect.height - pad - 6f);

            _minimap.EnsureLoaded();
            if (_minimap.HasData)
            {
                if (isFullMap)
                {
                    GUI.DrawTexture(view, _minimap.Texture, ScaleMode.StretchToFill);
                    var puv = _minimap.WorldToUV(session.Player.Position.x, session.Player.Position.z);
                    float px = view.x + Mathf.Clamp01(puv.x) * view.width;
                    float py = view.y + (1f - Mathf.Clamp01(puv.y)) * view.height;
                    GUI.Label(new Rect(px - 8f, py - 10f, 24f, 20f), "▲");
                }
                else
                {
                    // Zoomed crop centered on player position (north-up)
                    float fullSize = _minimap.HalfSpanM * 2f;
                    float uvSpan = Mathf.Clamp(session.MapModel.ZoomMeters / fullSize, 0.05f, 1f);
                    var center = _minimap.WorldToUV(session.Player.Position.x, session.Player.Position.z);
                    float ux = Mathf.Clamp(center.x - uvSpan * 0.5f, 0f, 1f - uvSpan);
                    float uy = Mathf.Clamp(center.y - uvSpan * 0.5f, 0f, 1f - uvSpan);
                    GUI.DrawTextureWithTexCoords(view, _minimap.Texture, new Rect(ux, uy, uvSpan, uvSpan));

                    float px = view.x + ((center.x - ux) / uvSpan) * view.width;
                    float py = view.y + (1f - ((center.y - uy) / uvSpan)) * view.height;
                    GUI.Label(new Rect(px - 8f, py - 10f, 24f, 20f), "▲");
                }
            }
            else
            {
                GUI.Label(new Rect(view.x + 8f, view.y + 8f, view.width - 16f, 20f), "지도 데이터 없음");
            }

            // Draw landmarks projected onto the map view
            var landmarks = session.WorldMap.Landmarks;
            for (int i = 0; i < landmarks.Count; ++i)
            {
                var lm = landmarks[i];
                float lx, ly;
                if (isFullMap && _minimap.HasData)
                {
                    var uv = _minimap.WorldToUV(lm.Position.x, lm.Position.z);
                    lx = view.x + Mathf.Clamp01(uv.x) * view.width;
                    ly = view.y + (1f - Mathf.Clamp01(uv.y)) * view.height;
                }
                else
                {
                    var pt = session.MapModel.Project(session.Player.Position, lm.Position, lm.Name);
                    lx = view.x + pt.X * view.width;
                    ly = view.y + (1f - pt.Y) * view.height;
                }
                GUI.Label(new Rect(lx - 20f, ly - 10f, 110f, 18f), $"• {lm.Name}");
            }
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
            if (item is PickupAdapter p) return $"{ItemDisplayNames.Get(p.itemId)} x{p.count}";
            if (item is LockerAdapter) return "거점 창고";
            if (item is CropPlotAdapter) return "텃밭";
            if (item is WorkbenchAdapter) return "작업대";
            if (item is CooktopAdapter) return "조리대";
            if (item is GeneratorAdapter g) return $"발전기 ({ItemDisplayNames.GetRegion(g.regionId)})";
            if (item is PowerSwitchAdapter sw) return $"배전반 ({ItemDisplayNames.GetRegion(sw.regionId)})";
            if (item is DoorPortalAdapter d) return d.label;
            return item.TargetId;
        }

        private static string FormatHomeWay(LeftBehind.World.HomeEntrance way)
        {
            switch (way)
            {
                case LeftBehind.World.HomeEntrance.Lobby: return "거점 로비";
                case LeftBehind.World.HomeEntrance.Home202: return "202호";
                default: return "야외";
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
                GUI.Label(new Rect(22, y, 130, 20), $"{ItemDisplayNames.Get(row.itemId)} x{row.count}");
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
                GUI.Label(new Rect(252, ly, 100, 20), $"{ItemDisplayNames.Get(row.itemId)} x{row.count}");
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
                if (GUI.Button(new Rect(458, y, 240, 24), recipe.DisplayName))
                {
                    session.Crafting.TryCraft(recipe.Id, session.Inventory, session.Skills, SkillStage.Studied, out bool ok, out _, out _);
                    session.LastMessage = ok ? $"{recipe.DisplayName} 제작 완료" : $"{recipe.DisplayName} 재료 부족/실패";
                }
                y += 26;
            }
        }

        private void DrawCookPanel()
        {
            GUI.Box(new Rect(448, 120, 260, 200), "조리대 요리 — ESC 닫기");
            if (GUI.Button(new Rect(618, 124, 82, 20), "닫기 (ESC)"))
            {
                session.ShowCookPanel = false;
                return;
            }
            float y = 148;
            foreach (var recipe in RecipeCatalog.All)
            {
                if (!recipe.IsCooking)
                    continue;
                if (GUI.Button(new Rect(458, y, 240, 24), recipe.DisplayName))
                {
                    session.Crafting.TryCook(recipe.Id, session.Inventory, session.Skills, out bool ok, out _, out _);
                    session.LastMessage = ok ? $"{recipe.DisplayName} 요리 완료" : $"{recipe.DisplayName} 재료 부족/실패";
                }
                y += 26;
            }
        }

        private void DrawFeaturePanel()
        {
            Rect rect = new Rect(12, 182, 460, 420);
            GUI.Box(rect, "생활·마을·탐사 (L / ESC 닫기)");
            if (GUI.Button(new Rect(rect.xMax - 90, rect.y + 4, 82, 20), "닫기 (ESC)"))
            {
                session.ShowFeaturePanel = false;
                return;
            }

            float y = rect.y + 32;
            // P9: Building & rooftop planter
            GUI.Label(new Rect(22, y, 440, 20), $"[거점 건설] 확장 Lv.{session.Building.BaseExpansionLevel} · 벽 {session.Building.CountByKind(LeftBehind.Simulation.BuildKind.Wall)} · 옥상화분 {session.Building.CountByKind(LeftBehind.Simulation.BuildKind.RooftopPlanter)}");
            y += 22;
            if (GUI.Button(new Rect(22, y, 140, 24), "방어벽 (판자 2)"))
            {
                int idx = session.Building.CountByKind(LeftBehind.Simulation.BuildKind.Wall) + 1;
                var entry = new LeftBehind.Simulation.PlacedBuildEntry($"wall_{idx}", "home202", LeftBehind.Simulation.BuildKind.Wall, "WoodPlank", idx * 1.5f, 0, 1, 0);
                bool ok = session.Building.TryPlace(entry, session.Inventory);
                session.LastMessage = ok ? "방어벽 설치 완료" : "판자 부족 또는 위치 겹침";
                session.EvaluateQuestProgress();
            }
            if (GUI.Button(new Rect(168, y, 140, 24), "옥상화분 (판자 3)"))
            {
                int idx = session.Building.CountByKind(LeftBehind.Simulation.BuildKind.RooftopPlanter) + 1;
                bool ok = session.PlaceRooftopPlanter($"roof_{idx}", "home202", idx * 1.5f, 4, 2, out _);
                session.LastMessage = ok ? "옥상 화분 설치 완료" : "판자 부족 또는 위치 겹침";
            }
            if (GUI.Button(new Rect(314, y, 140, 24), "거점 확장 (판자 10)"))
            {
                bool ok = session.Building.TryExpandBase(session.Inventory, 10);
                session.LastMessage = ok ? $"거점 Lv.{session.Building.BaseExpansionLevel} 확장 완료" : "판자 부족";
            }

            y += 32;
            // P10 & P11: NPC & Relationship
            string npcInfo = "등록된 NPC 없음";
            if (session.Npcs.TryGet("npc_minji", out var minji))
            {
                int aff = 0;
                foreach (var rel in session.Relationships.Capture())
                    if (rel.aId == "npc_minji" || rel.bId == "npc_minji") aff = rel.affinity;
                npcInfo = $"민지 (농부) · 포만 {Mathf.RoundToInt(minji.hunger)} · 호감도 {aff}";
            }
            GUI.Label(new Rect(22, y, 440, 20), $"[동료·관계] {npcInfo}");
            y += 22;
            if (GUI.Button(new Rect(22, y, 140, 24), "대화 (일 1회 +5)"))
                session.LastMessage = session.TalkToNpc("npc_minji") ? "민지와 대화 (+5)" : "오늘 이미 대화했습니다.";
            if (GUI.Button(new Rect(168, y, 140, 24), "라면 선물 (+12)"))
                session.LastMessage = session.GiftNpc("npc_minji", "InstantNoodles") ? "라면 선물 (+12)" : "라면이 부족합니다.";
            if (GUI.Button(new Rect(314, y, 140, 24), "밥 선물 (+20)"))
                session.LastMessage = session.GiftNpc("npc_minji", "CookedRice") ? "밥 선물 (+20)" : "밥이 부족합니다.";

            y += 32;
            // P12: Barter Economy
            GUI.Label(new Rect(22, y, 440, 20), "[물물교환]");
            y += 22;
            foreach (var offer in session.Economy.Capture())
            {
                string label = $"{ItemDisplayNames.Get(offer.giveItemId)} {offer.giveCount} → {ItemDisplayNames.Get(offer.receiveItemId)} {offer.receiveCount} (재고 {offer.stock})";
                if (GUI.Button(new Rect(22, y, 432, 22), label))
                    session.LastMessage = session.Economy.TryExecuteBarter(offer.offerId, session.Inventory) ? "교환 완료" : "재고/재료 부족";
                y += 24;
            }

            y += 8;
            // P13: Exploration
            GUI.Label(new Rect(22, y, 440, 20), $"[탐사] 이동수단: {FormatTransport(session.Exploration.ActiveTransport)}");
            y += 22;
            if (GUI.Button(new Rect(22, y, 100, 22), "도보")) session.Exploration.ActiveTransport = LeftBehind.Simulation.TransportKind.Walk;
            if (GUI.Button(new Rect(128, y, 100, 22), "자전거")) session.Exploration.ActiveTransport = LeftBehind.Simulation.TransportKind.Bicycle;
            if (GUI.Button(new Rect(234, y, 108, 22), "역 탐사"))
            {
                session.LastMessage = session.TravelToRegion("station", out float h) ? $"역 탐사 완료 ({h:0.0}시간 경과)" : "탐사 실패";
                session.EvaluateQuestProgress();
            }
            if (GUI.Button(new Rect(348, y, 106, 22), "시장 탐사"))
                session.LastMessage = session.TravelToRegion("market", out float h) ? $"시장 탐사 완료 ({h:0.0}시간 경과)" : "탐사 실패";

            y += 30;
            // P14: Crises
            GUI.Label(new Rect(22, y, 440, 20), $"[위기] 활성 {session.Crises.ActiveCount}건");
            y += 22;
            if (GUI.Button(new Rect(22, y, 210, 22), "테스트: 한파 날씨 전환"))
            {
                session.Clock.Weather = LeftBehind.Simulation.WorldWeather.Cold;
                session.EvaluateScheduledCrises();
                session.LastMessage = "한파 발생 테스트";
            }
            if (GUI.Button(new Rect(244, y, 210, 22), "로비 전력 복구(정전 해제)"))
            {
                session.RestoreRegionGridPower("lobby");
                session.LastMessage = "로비 전력 복구";
            }

            y += 30;
            // P15: Quests
            GUI.Label(new Rect(22, y, 440, 20), "[퀘스트]");
            y += 20;
            foreach (var q in session.Quests.CaptureQuests())
            {
                string st = q.status == LeftBehind.Simulation.QuestStatus.Completed ? "완료" : "진행 중";
                GUI.Label(new Rect(26, y, 430, 18), $"• {q.title} — {st}");
                y += 18;
            }
        }

        private static string FormatTransport(LeftBehind.Simulation.TransportKind t)
        {
            switch (t)
            {
                case LeftBehind.Simulation.TransportKind.Bicycle: return "자전거";
                case LeftBehind.Simulation.TransportKind.Motorbike: return "오토바이";
                case LeftBehind.Simulation.TransportKind.Car: return "자동차";
                default: return "도보";
            }
        }
    }
}
