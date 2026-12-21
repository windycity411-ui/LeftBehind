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
        private float _fullMapZoomMeters = 600f;
        private Vector2 _fullMapCenterUV = new Vector2(0.5f, 0.5f);
        private bool _fullMapInitialized;
        private bool _isPanningFullMap;
        private Vector2 _lastPanMousePos;
        private bool _wasFullMapOpen;

        private string _overheadText;
        private Color _overheadColor = Color.white;
        private float _overheadTimer = -1f;
        private const float OverheadHoldSeconds = 2.0f;
        private const float OverheadFadeSeconds = 0.6f;

        private void Update()
        {
            if (_overheadTimer >= 0f)
            {
                _overheadTimer += Time.deltaTime;
                if (_overheadTimer >= OverheadHoldSeconds + OverheadFadeSeconds)
                    _overheadTimer = -1f;
            }
        }

        public void ShowOverheadFeedback(string message, bool isSuccess)
        {
            _overheadText = message;
            _overheadColor = isSuccess ? new Color(0.55f, 1.0f, 0.55f, 1f) : new Color(1.0f, 0.48f, 0.45f, 1f);
            _overheadTimer = 0f;
        }

        private void OnGUI()
        {
            if (session == null)
                return;

            if (FirstDayQuest.InputLocked || (InspectView.Instance != null && InspectView.Instance.IsInspecting)) return;
            session.EnsureInitialized();
            DrawWorldLabels();
            DrawOverheadFeedback();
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
            GUI.Label(new Rect(22, 54, 340, 20), $"{hud.ZoneText} · 높이 {session.Player.Position.y:0.0}m · 포만 {hud.Hunger} · 기력 {hud.Energy} · 체온 {hud.Warmth}");
            GUI.Label(new Rect(22, 74, 340, 20), $"{FormatHomeWay(session.WorldMap.CurrentHomeWay)} · {powerText} · {waterText} · {fridgeText}");
            GUI.Label(new Rect(22, 92, 340, 20), $"거점 Lv.{session.Building.BaseExpansionLevel} · NPC {session.Npcs.Capture().Length} · 위기 {session.Crises.ActiveCount} · 유산 {session.Chronicle.LegacyPoints}");
            GUI.Label(new Rect(22, 110, 340, 20), string.IsNullOrEmpty(hud.InteractionPrompt) ? session.LastMessage : hud.InteractionPrompt);

            // U4: Live north-up minimap in top-right corner with OSM roads & buildings.
            Rect miniRect = new Rect(Screen.width - 212, 12, 200, 200);
            DrawMinimap(miniRect, $"마을 미니맵 (N↑) {Mathf.RoundToInt(session.MapModel.ZoomMeters)}m", isFullMap: false);
            if (GUI.Button(new Rect(miniRect.xMax - 54, miniRect.yMax - 24, 22, 18), "+"))
                session.MapModel.SetZoom(session.MapModel.ZoomMeters * 0.75f);
            if (GUI.Button(new Rect(miniRect.xMax - 28, miniRect.yMax - 24, 22, 18), "-"))
                session.MapModel.SetZoom(session.MapModel.ZoomMeters * 1.33f);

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

            bool isFullOpen = session.MapModel.IsFullMapOpen;
            if (isFullOpen && !_wasFullMapOpen)
            {
                _minimap.EnsureLoaded();
                if (_minimap.HasData)
                    _fullMapCenterUV = _minimap.WorldToUV(session.Player.Position.x, session.Player.Position.z);
                _fullMapInitialized = true;
            }
            if (!isFullOpen)
                _isPanningFullMap = false;
            _wasFullMapOpen = isFullOpen;

            if (isFullOpen)
            {
                Rect mapRect = new Rect(Screen.width * 0.15f, Screen.height * 0.1f, Screen.width * 0.7f, Screen.height * 0.8f);
                DrawMinimap(mapRect, $"마을 전체 지도 ({Mathf.RoundToInt(_fullMapZoomMeters)}m · 휠 확대/축소 · 드래그 이동) · {MapViewModel.Attribution}", isFullMap: true);
                if (GUI.Button(new Rect(mapRect.xMax - 90, mapRect.y + 4, 82, 20), "닫기 (ESC)"))
                    session.MapModel.IsFullMapOpen = false;
                if (GUI.Button(new Rect(mapRect.x + 8, mapRect.y + 4, 28, 20), "+"))
                    AdjustFullMapZoom(0.75f);
                if (GUI.Button(new Rect(mapRect.x + 40, mapRect.y + 4, 28, 20), "-"))
                    AdjustFullMapZoom(1.33f);
                if (GUI.Button(new Rect(mapRect.x + 72, mapRect.y + 4, 58, 20), "내 위치"))
                {
                    if (_minimap.HasData)
                        _fullMapCenterUV = _minimap.WorldToUV(session.Player.Position.x, session.Player.Position.z);
                }
                if (GUI.Button(new Rect(mapRect.x + 134, mapRect.y + 4, 46, 20), "전체"))
                {
                    float fullSize = _minimap.HasData ? _minimap.HalfSpanM * 2f : 1000f;
                    _fullMapZoomMeters = fullSize;
                    _fullMapCenterUV = new Vector2(0.5f, 0.5f);
                }
            }
        }

        private void AdjustFullMapZoom(float factor)
        {
            float maxMeters = _minimap.HasData ? _minimap.HalfSpanM * 2f : 1000f;
            _fullMapZoomMeters = Mathf.Clamp(_fullMapZoomMeters * factor, 60f, maxMeters);
        }

        private void DrawMinimap(Rect rect, string title, bool isFullMap)
        {
            GUI.Box(rect, title);
            float pad = 26f;
            Rect view = new Rect(rect.x + 6f, rect.y + pad, rect.width - 12f, rect.height - pad - 6f);

            _minimap.EnsureLoaded();
            float fullSize = _minimap.HasData ? _minimap.HalfSpanM * 2f : 1000f;
            float zoomMeters = isFullMap ? _fullMapZoomMeters : session.MapModel.ZoomMeters;
            float uvSpan = Mathf.Clamp(zoomMeters / fullSize, 0.05f, 1f);

            // Handle mouse wheel zoom and full-map drag panning before drawing.
            Event e = Event.current;
            if (e != null && view.Contains(e.mousePosition))
            {
                if (e.type == EventType.ScrollWheel)
                {
                    float factor = e.delta.y > 0f ? 1.2f : 0.83f;
                    if (isFullMap)
                        AdjustFullMapZoom(factor);
                    else
                        session.MapModel.SetZoom(session.MapModel.ZoomMeters * factor);
                    zoomMeters = isFullMap ? _fullMapZoomMeters : session.MapModel.ZoomMeters;
                    uvSpan = Mathf.Clamp(zoomMeters / fullSize, 0.05f, 1f);
                    e.Use();
                }
                else if (isFullMap && e.type == EventType.MouseDown && (e.button == 0 || e.button == 1))
                {
                    _isPanningFullMap = true;
                    _lastPanMousePos = e.mousePosition;
                    e.Use();
                }
            }

            if (isFullMap && _isPanningFullMap && e != null)
            {
                if (e.type == EventType.MouseDrag)
                {
                    Vector2 delta = e.mousePosition - _lastPanMousePos;
                    _lastPanMousePos = e.mousePosition;
                    if (view.width > 1f && view.height > 1f)
                    {
                        _fullMapCenterUV.x -= (delta.x / view.width) * uvSpan;
                        _fullMapCenterUV.y += (delta.y / view.height) * uvSpan;
                        _fullMapCenterUV.x = Mathf.Clamp(_fullMapCenterUV.x, uvSpan * 0.5f, 1f - uvSpan * 0.5f);
                        _fullMapCenterUV.y = Mathf.Clamp(_fullMapCenterUV.y, uvSpan * 0.5f, 1f - uvSpan * 0.5f);
                    }
                    e.Use();
                }
                else if (e.type == EventType.MouseUp)
                {
                    _isPanningFullMap = false;
                    e.Use();
                }
            }

            if (_minimap.HasData)
            {
                Vector2 center;
                if (isFullMap)
                {
                    if (!_fullMapInitialized)
                    {
                        _fullMapCenterUV = _minimap.WorldToUV(session.Player.Position.x, session.Player.Position.z);
                        _fullMapInitialized = true;
                    }
                    center = _fullMapCenterUV;
                }
                else
                {
                    center = _minimap.WorldToUV(session.Player.Position.x, session.Player.Position.z);
                }

                float ux = Mathf.Clamp(center.x - uvSpan * 0.5f, 0f, 1f - uvSpan);
                float uy = Mathf.Clamp(center.y - uvSpan * 0.5f, 0f, 1f - uvSpan);
                GUI.DrawTextureWithTexCoords(view, _minimap.Texture, new Rect(ux, uy, uvSpan, uvSpan));

                // Clip player arrow and landmarks strictly inside the map viewport.
                GUI.BeginClip(view);
                var puv = _minimap.WorldToUV(session.Player.Position.x, session.Player.Position.z);
                float px = ((puv.x - ux) / uvSpan) * view.width;
                float py = (1f - ((puv.y - uy) / uvSpan)) * view.height;
                if (px >= -12f && px <= view.width + 12f && py >= -12f && py <= view.height + 12f)
                    GUI.Label(new Rect(px - 8f, py - 10f, 24f, 20f), "▲");

                var landmarks = session.WorldMap.Landmarks;
                for (int i = 0; i < landmarks.Count; ++i)
                {
                    var lm = landmarks[i];
                    var uv = _minimap.WorldToUV(lm.Position.x, lm.Position.z);
                    float lx = ((uv.x - ux) / uvSpan) * view.width;
                    float ly = (1f - ((uv.y - uy) / uvSpan)) * view.height;
                    if (lx >= -10f && lx <= view.width + 10f && ly >= -10f && ly <= view.height + 10f)
                        GUI.Label(new Rect(lx - 12f, ly - 10f, 120f, 18f), $"• {lm.Name}");
                }

                // 현재 퀘스트 목표 마커 (ObjectiveHud). 미니맵·전체 지도 공용. 다른 층이면 "★ ↑3층" 표시.
                if (ObjectiveHud.Instance != null && ObjectiveHud.Instance.HasMarker)
                {
                    Vector3 mPos = ObjectiveHud.Instance.MarkerWorldPosition;
                    Vector2 mUv = _minimap.WorldToUV(mPos.x, mPos.z);
                    float mx = ((mUv.x - ux) / uvSpan) * view.width;
                    float my = (1f - ((mUv.y - uy) / uvSpan)) * view.height;
                    if (mx >= -16f && mx <= view.width + 16f && my >= -16f && my <= view.height + 16f)
                    {
                        string label = ObjectiveHud.Instance.GetMinimapMarkerLabel(session.Player.Position.y);
                        GUI.Label(new Rect(mx - 10f, my - 10f, 80f, 20f), label);
                    }
                }
                GUI.EndClip();
            }
            else
            {
                GUI.Label(new Rect(view.x + 8f, view.y + 8f, view.width - 16f, 20f), "지도 데이터 없음");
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
            if (item is QuestItemAdapter q) return q.displayName;
            if (item is RoomDoorAdapter door) return door.doorLabel;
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
                if (row.itemId == "MomsDiary" && session.TryGetComponent<FirstDayQuest>(out var firstDay))
                {
                    if (GUI.Button(new Rect(22, y, 130, 20), "엄마의 일기장")) firstDay.ReadAgain();
                    y += 22;
                    continue;
                }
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
            GUI.Box(new Rect(448, 120, 340, 240), "작업대 제작 — E / ESC 닫기");
            if (GUI.Button(new Rect(698, 124, 82, 20), "닫기 (ESC)"))
            {
                session.ShowCraftPanel = false;
                return;
            }
            float y = 148;
            foreach (var recipe in RecipeCatalog.All)
            {
                if (!recipe.IsWorkbenchCraft)
                    continue;
                string costText = FormatRecipeCosts(recipe);
                if (GUI.Button(new Rect(458, y, 320, 26), $"{recipe.DisplayName}  ({costText})"))
                {
                    if (session.Skills.GetStage(recipe.SkillId) < SkillStage.Studied)
                    {
                        string msg = $"{recipe.DisplayName}: 기술({recipe.SkillId}) 미습득";
                        session.LastMessage = msg;
                        ShowOverheadFeedback(msg, isSuccess: false);
                    }
                    else if (!session.Crafting.HasIngredients(recipe, session.Inventory))
                    {
                        string msg = $"{recipe.DisplayName}: 재료 부족";
                        session.LastMessage = $"{msg} ({costText})";
                        ShowOverheadFeedback(msg, isSuccess: false);
                    }
                    else
                    {
                        bool executed = session.Crafting.TryCraft(recipe.Id, session.Inventory, session.Skills, SkillStage.Studied, out bool ok, out _, out _);
                        string msg = executed
                            ? (ok ? $"{recipe.DisplayName} 제작 성공!" : $"{recipe.DisplayName} 제작 실패")
                            : $"{recipe.DisplayName} 제작 불가";
                        session.LastMessage = executed
                            ? (ok ? $"{recipe.DisplayName} 제작 완료" : $"{recipe.DisplayName} 제작 실패 (재료 일부 소모)")
                            : $"{recipe.DisplayName} 제작 불가 (가방 공간/상태 확인)";
                        ShowOverheadFeedback(msg, isSuccess: executed && ok);
                    }
                }
                y += 30;
            }
        }

        private void DrawCookPanel()
        {
            GUI.Box(new Rect(448, 120, 340, 240), "조리대 요리 — E / ESC 닫기");
            if (GUI.Button(new Rect(698, 124, 82, 20), "닫기 (ESC)"))
            {
                session.ShowCookPanel = false;
                return;
            }
            float y = 148;
            foreach (var recipe in RecipeCatalog.All)
            {
                if (!recipe.IsCooking)
                    continue;
                string costText = FormatRecipeCosts(recipe);
                if (GUI.Button(new Rect(458, y, 320, 26), $"{recipe.DisplayName}  ({costText})"))
                {
                    if (session.Skills.GetStage(recipe.SkillId) < SkillStage.Studied)
                    {
                        string msg = $"{recipe.DisplayName}: 기술({recipe.SkillId}) 미습득";
                        session.LastMessage = msg;
                        ShowOverheadFeedback(msg, isSuccess: false);
                    }
                    else if (!session.Crafting.HasIngredients(recipe, session.Inventory))
                    {
                        string msg = $"{recipe.DisplayName}: 재료 부족";
                        session.LastMessage = $"{msg} ({costText})";
                        ShowOverheadFeedback(msg, isSuccess: false);
                    }
                    else
                    {
                        bool executed = session.Crafting.TryCook(recipe.Id, session.Inventory, session.Skills, out bool ok, out _, out _);
                        string msg = executed
                            ? (ok ? $"{recipe.DisplayName} 요리 성공!" : $"{recipe.DisplayName} 요리 실패 (탄 밥)")
                            : $"{recipe.DisplayName} 요리 불가";
                        session.LastMessage = executed
                            ? (ok ? $"{recipe.DisplayName} 요리 완료" : $"{recipe.DisplayName} 요리 실패 (탄 밥)")
                            : $"{recipe.DisplayName} 요리 불가 (가방 공간/상태 확인)";
                        ShowOverheadFeedback(msg, isSuccess: executed && ok);
                    }
                }
                y += 30;
            }
        }

        private void DrawOverheadFeedback()
        {
            if (_overheadTimer < 0f || string.IsNullOrEmpty(_overheadText))
                return;

            Camera cam = Camera.main;
            if (cam == null)
                return;

            var p = session.Player.Position;
            Vector3 worldPos = new Vector3(p.x, p.y + 2.2f, p.z);
            Vector3 screen = cam.WorldToScreenPoint(worldPos);
            if (screen.z <= 0f)
                return;

            float alpha = 1f;
            if (_overheadTimer > OverheadHoldSeconds)
            {
                float t = (_overheadTimer - OverheadHoldSeconds) / OverheadFadeSeconds;
                alpha = Mathf.Clamp01(1f - t);
            }

            const float width = 220f;
            const float height = 28f;
            Rect rect = new Rect(screen.x - width * 0.5f, Screen.height - screen.y - height * 0.5f, width, height);

            Color prevColor = GUI.color;
            Color bgCol = new Color(1f, 1f, 1f, alpha);
            GUI.color = bgCol;
            GUI.Box(rect, string.Empty);

            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            Color textCol = _overheadColor;
            textCol.a = alpha;
            style.normal.textColor = textCol;
            GUI.Label(rect, _overheadText, style);
            GUI.color = prevColor;
        }

        private string FormatRecipeCosts(RecipeDef recipe)
        {
            var parts = new string[recipe.Inputs.Length];
            for (int i = 0; i < recipe.Inputs.Length; ++i)
            {
                var input = recipe.Inputs[i];
                int have = session.Inventory.Count(Container.Bag, input.itemId);
                parts[i] = $"{ItemDisplayNames.Get(input.itemId)} {have}/{input.count}";
            }
            return string.Join(", ", parts);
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
