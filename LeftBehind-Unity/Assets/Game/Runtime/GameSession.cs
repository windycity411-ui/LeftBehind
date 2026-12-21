using System;
using System.Collections.Generic;
using UnityEngine;
using LeftBehind.Core;
using LeftBehind.Crafting;
using LeftBehind.Farming;
using LeftBehind.Inventory;
using LeftBehind.Player;
using LeftBehind.Save;
using LeftBehind.Simulation;
using LeftBehind.Skills;
using LeftBehind.Survival;
using LeftBehind.UI;
using LeftBehind.World;

namespace LeftBehind.Runtime
{
    public sealed class GameSession : MonoBehaviour
    {
        public string mapName = "LB_Bongdam_Blockout";
        public string overrideSaveDirectory;
        public bool seedStarterDataOnNewGame = true;

        public InventoryService Inventory { get; private set; }
        public SkillService Skills { get; private set; }
        public SurvivalService Survival { get; private set; }
        public CraftingService Crafting { get; private set; }
        public WorldClockService Clock { get; private set; }
        public BaseResourceService BaseResources { get; private set; }
        public RegionalGridService Regions { get; private set; }
        public SeasonWeatherService Seasons { get; private set; }
        public BaseBuildingService Building { get; private set; }
        public NpcScheduleService Npcs { get; private set; }
        public RelationshipService Relationships { get; private set; }
        public EconomyService Economy { get; private set; }
        public ExplorationService Exploration { get; private set; }
        public CrisisEventService Crises { get; private set; }
        public QuestStoryService Quests { get; private set; }
        public AppearanceService Appearance { get; private set; }
        public LegacyChronicleService Chronicle { get; private set; }
        public PlayerStateService Player { get; private set; }
        public InteractionService Interaction { get; private set; }
        public WorldMapService WorldMap { get; private set; }
        public HudViewModel HudModel { get; private set; }
        public MapViewModel MapModel { get; private set; }
        public SaveStorageService SaveStorage { get; private set; }

        public string LastMessage { get; set; } = string.Empty;
        public string LastLoadError { get; private set; } = string.Empty;
        public bool ShowInventoryPanel { get; set; }
        public bool ShowCraftPanel { get; set; }
        public bool ShowCookPanel { get; set; }
        public bool ShowFeaturePanel { get; set; }

        private readonly List<CropPlotService> _plots = new List<CropPlotService>();
        private readonly HashSet<string> _rooftopPlotIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _pickupRemaining = new Dictionary<string, int>(StringComparer.Ordinal);
        private bool _initialized;

        private void Awake()
        {
            EnsureInitialized();
            if (seedStarterDataOnNewGame && !SaveStorage.TryRead(mapName, out _, out _))
                SeedStarterData();
        }

        public void SeedStarterData()
        {
            EnsureInitialized();
            Skills.LearnFromRelic("Farming", "농사", 2);
            Skills.LearnFromRelic("Welding", "용접", 2);
            Skills.LearnFromRelic("Cooking", "요리", 2);
            Skills.LearnFromRelic("Electrical", "전기", 2);
            Inventory.Add(Container.Bag, "VegetableSeeds", 3);
            Inventory.Add(Container.Bag, "RiceSeeds", 3);
            Inventory.Add(Container.Bag, "InstantNoodles", 1);
            Inventory.Add(Container.Bag, "Screwdriver", 1);
            Inventory.Add(Container.Bag, "Gasoline", 1);
            EnsureDefaultContent();
        }

        // Chloe #2: Add-if-missing migration so older saves gain default NPC, offers, regions, and quests
        // without ever overwriting existing entries.
        public void EnsureDefaultContent()
        {
            if (!Npcs.TryGet("npc_minji", out _))
                Npcs.Register(new NpcState("npc_minji", "민지", NpcRole.Farmer, hunger: 85f));

            bool hasRiceOffer = false, hasWoodOffer = false;
            foreach (var o in Economy.Capture())
            {
                if (o.offerId == "offer_rice_veg") hasRiceOffer = true;
                if (o.offerId == "offer_wood_plank") hasWoodOffer = true;
            }
            if (!hasRiceOffer) Economy.RegisterOffer(new BarterOffer("offer_rice_veg", "Rice", 1, "Vegetables", 2, 3));
            if (!hasWoodOffer) Economy.RegisterOffer(new BarterOffer("offer_wood_plank", "ScrapWood", 2, "WoodPlank", 2, 3));

            bool hasStation = false, hasMarket = false;
            foreach (var r in Exploration.Capture())
            {
                if (r.regionId == "station") hasStation = true;
                if (r.regionId == "market") hasMarket = true;
            }
            if (!hasStation) Exploration.RegisterRegion("station", 4.5f, discovered: false);
            if (!hasMarket) Exploration.RegisterRegion("market", 6.0f, discovered: false);

            if (GetComponent<FirstDayQuest>() == null)
                Quests.RegisterQuest("q_moms_diary", "엄마의 일기장 찾기", QuestStatus.Active);
            Quests.RegisterQuest("q_restore_power", "거점 전력 복구", QuestStatus.Active);
            Quests.RegisterQuest("q_build_wall", "거점 방어벽 건설", QuestStatus.Active);
            Quests.RegisterQuest("q_discover_station", "인근 역 탐사", QuestStatus.Active);
        }

        public void EnsureInitialized()
        {
            if (_initialized)
                return;

            Inventory = new InventoryService();
            Skills = new SkillService();
            Survival = new SurvivalService();
            Crafting = new CraftingService();
            Clock = new WorldClockService();
            BaseResources = new BaseResourceService();
            Regions = new RegionalGridService();
            ConfigureDefaultRegions();
            Seasons = new SeasonWeatherService();
            Building = new BaseBuildingService();
            Npcs = new NpcScheduleService();
            Relationships = new RelationshipService();
            Economy = new EconomyService();
            Exploration = new ExplorationService();
            Crises = new CrisisEventService();
            Quests = new QuestStoryService();
            Appearance = new AppearanceService();
            Chronicle = new LegacyChronicleService();
            Player = new PlayerStateService();
            Interaction = new InteractionService();
            WorldMap = new WorldMapService { ActiveMapName = mapName };
            ConfigureDefaultWorldZones();
            HudModel = new HudViewModel();
            MapModel = new MapViewModel();

            string saveDir = string.IsNullOrEmpty(overrideSaveDirectory)
                ? Application.persistentDataPath
                : overrideSaveDirectory;
            SaveStorage = new SaveStorageService(saveDir);
            _initialized = true;
        }

        public void RegisterPlot(CropPlotService plot)
        {
            if (plot != null && !_plots.Contains(plot))
                _plots.Add(plot);
        }

        public void UnregisterPlot(CropPlotService plot)
        {
            if (plot != null)
                _plots.Remove(plot);
        }

        public void SetPickupRemaining(string targetId, int remaining)
        {
            if (string.IsNullOrEmpty(targetId))
                return;
            _pickupRemaining[targetId] = Math.Max(0, remaining);
        }

        public void ClearPickupRemaining(string targetId)
        {
            if (!string.IsNullOrEmpty(targetId))
                _pickupRemaining.Remove(targetId);
        }

        public int GetPickupRemaining(string targetId, int fallback)
        {
            return targetId != null && _pickupRemaining.TryGetValue(targetId, out int rem) ? rem : fallback;
        }

        public void StepSimulation(float deltaSeconds)
        {
            EnsureInitialized();
            if (deltaSeconds <= 0f)
                return;

            float gameHours = deltaSeconds * Clock.GameMinutesPerSecond / 60f;
            Clock.AdvanceHours(gameHours);

            WeatherKind weather = ToSurvivalWeather(Clock.Weather);
            Survival.Tick(
                gameHours,
                weather,
                Clock.IsNight,
                WorldMap.IsNearCampfire(Player.Position),
                WorldMap.IsSheltered(Player.Position),
                Player.IsMoving,
                string.Equals(mapName, "LB_Bongdam_Blockout", StringComparison.Ordinal));

            bool isRain = Clock.Weather == WorldWeather.Rain;
            bool isCold = Clock.Weather == WorldWeather.Cold;
            SeasonKind season = SeasonWeatherService.GetSeason(Clock.Day);
            float farmerMult = GetFarmerGrowthMultiplier();
            for (int i = 0; i < _plots.Count; ++i)
            {
                float seasonMult = SeasonWeatherService.GetCropSeasonMultiplier(season, _plots[i].State.isRice);
                _plots[i].Tick(gameHours * seasonMult * farmerMult, isRain, isCold);
            }

            Regions.Tick(gameHours, Clock.IsNight, Clock.Weather, id => BaseResources.IsRegionGeneratorRepaired(id));
            Seasons.TickSpoilage(gameHours, season, Regions.HasPower(GetCurrentRegionId()));
            Npcs.Tick(gameHours, Clock.Hour, Inventory, "CookedRice", Clock.Day);
            Economy.RestockDaily(Clock.Day);
            EvaluateScheduledCrises();
            Crises.Tick(gameHours);
            EvaluateQuestProgress();
        }

        // P9: Place rooftop planter with region/overlap check and register a linked CropPlotService.
        public bool PlaceRooftopPlanter(string stableId, string regionId, float x, float y, float z, out CropPlotService linkedPlot)
        {
            linkedPlot = null;
            var entry = new PlacedBuildEntry(stableId, regionId, BuildKind.RooftopPlanter, "WoodPlank", x, y, z, 0f);
            if (!Building.TryPlace(entry, Inventory, 0.8f, id => Regions.TryGetRegion(id, out _)))
                return false;

            linkedPlot = new CropPlotService(stableId);
            _rooftopPlotIds.Add(stableId);
            RegisterPlot(linkedPlot);
            return true;
        }

        // P10: Active working Farmer NPC boosts crop growth by +20%.
        public float GetFarmerGrowthMultiplier()
        {
            var list = Npcs.Capture();
            for (int i = 0; i < list.Length; ++i)
            {
                if (list[i].npcId == "npc_minji" && TryGetComponent<GardenQuest>(out var garden) && garden.Step < 6)
                    continue;
                if (list[i].alive && list[i].role == NpcRole.Farmer && list[i].activity == NpcActivity.Work)
                    return 1.2f;
            }
            return 1.0f;
        }

        // P11: Daily talk limit (once per day per NPC) + curated gift affinity table.
        public static int GetGiftAffinity(string itemId)
        {
            switch (itemId)
            {
                case "CookedRice": return 20;
                case "NoodleSoup": return 18;
                case "VeggieSoup": return 18;
                case "VeggieStew": return 16;
                case "InstantNoodles": return 12;
                case "Bandage": return 10;
                case "Vegetables": return 8;
                default: return 0; // Non-gift items (ScrapWood, Gasoline, tools, etc.) rejected.
            }
        }

        public bool TalkToNpc(string npcId)
        {
            if (!Npcs.TryMarkTalkedToday(npcId, Clock.Day))
                return false;
            return Relationships.AdjustAffinity("player", npcId, 5);
        }

        public bool GiftNpc(string npcId, string itemId)
        {
            int gain = GetGiftAffinity(itemId);
            if (gain <= 0)
                return false;
            if (!Npcs.TryGet(npcId, out var npc) || !npc.alive)
                return false;
            if (!Inventory.TryRemove(Container.Bag, itemId, 1))
                return false;
            return Relationships.AdjustAffinity("player", npcId, gain);
        }

        // P13: Travel wired directly to Clock + Survival updates.
        public bool TravelToRegion(string regionId, out float travelHours)
        {
            return Exploration.TryTravel(regionId, Inventory, out travelHours, h =>
            {
                Clock.AdvanceHours(h);
                Survival.Tick(h, ToSurvivalWeather(Clock.Weather), Clock.IsNight,
                    false, false, true, false);
            });
        }

        // P14: Scheduled crisis triggers without stacking duplicates, allow re-trigger after resolution,
        // plus explicit grid power switch resolution path.
        public void EvaluateScheduledCrises()
        {
            if (Clock.Weather == WorldWeather.Cold && !HasActiveCrisisOfKind(CrisisKind.ColdSnap))
                Crises.Trigger(new ActiveCrisisEntry($"cold_snap_d{Clock.Day}_{Mathf.FloorToInt(Clock.Hour)}", CrisisKind.ColdSnap, 6f, 2, false, "outdoor"), Regions);
            if (Clock.Day >= 5 && Regions.TryGetRegion("lobby", out var lobby) && lobby.gridPowerOn && !HasCrisis("blackout_d5"))
                Crises.Trigger(new ActiveCrisisEntry("blackout_d5", CrisisKind.Blackout, 0f, 3, false, "lobby"), Regions);
        }

        private bool HasActiveCrisisOfKind(CrisisKind kind)
        {
            foreach (var c in Crises.Capture())
                if (c.kind == kind && !c.resolved) return true;
            return false;
        }

        public bool RestoreRegionGridPower(string regionId)
        {
            if (!Regions.SetGridPower(regionId, true))
                return false;
            foreach (var c in Crises.Capture())
            {
                if (!c.resolved && c.kind == CrisisKind.Blackout &&
                    string.Equals(c.regionId, regionId, StringComparison.Ordinal))
                {
                    Crises.Resolve(c.eventId, Regions);
                }
            }
            return true;
        }

        private bool HasActiveCrisis(string eventId)
        {
            foreach (var c in Crises.Capture())
                if (c.eventId == eventId && !c.resolved) return true;
            return false;
        }

        private bool HasCrisis(string eventId)
        {
            foreach (var c in Crises.Capture())
                if (c.eventId == eventId) return true;
            return false;
        }

        // P15: Automatic quest progression tied to real world state.
        public void EvaluateQuestProgress()
        {
            if (BaseResources.HasAnyPower)
                Quests.Advance("q_restore_power", 1, complete: true);
            if (Building.CountByKind(BuildKind.Wall) > 0)
                Quests.Advance("q_build_wall", 1, complete: true);
            var discovered = Exploration.Capture();
            for (int i = 0; i < discovered.Length; ++i)
            {
                if (string.Equals(discovered[i].regionId, "station", StringComparison.Ordinal) && discovered[i].discovered)
                    Quests.Advance("q_discover_station", 1, complete: true);
            }
        }

        private void Update()
        {
            StepSimulation(Time.deltaTime);

            // 클로즈업 조사·대화 중에는 ESC/L/F/Tab/M 단축키를 처리하지 않는다.
            // F5 저장·F9 불러오기는 허용한다: 클로즈업 상태는 저장하지 않고, 불러오기는 ApplyValidatedState에서
            // InspectView.ForceReset()으로 3인칭 상태로 되돌린다 (지시서 2-4).
            // 시뮬레이션 진행은 위에서 유지하고, ESC 복귀는 InspectView.LateUpdate에서 처리한다.
            if ((InspectView.Instance != null && InspectView.Instance.IsInspecting) || FirstDayQuest.InputLocked)
            {
                if (Input.GetKeyDown(KeyCode.F5))
                    LastMessage = SaveGame() ? "저장 완료" : "저장 실패";
                if (Input.GetKeyDown(KeyCode.F9))
                    LastMessage = LoadGame(out bool bakInspect) ? (bakInspect ? "백업에서 복원" : "불러오기 완료") : "저장 데이터 없음";
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (ShowCraftPanel) ShowCraftPanel = false;
                if (ShowCookPanel) ShowCookPanel = false;
                if (ShowInventoryPanel) ShowInventoryPanel = false;
                if (ShowFeaturePanel) ShowFeaturePanel = false;
                if (MapModel.IsFullMapOpen) MapModel.IsFullMapOpen = false;
            }
            if (Input.GetKeyDown(KeyCode.L))
                ShowFeaturePanel = !ShowFeaturePanel;
            if (Input.GetKeyDown(KeyCode.F))
            {
                if (Survival.EatBestFood(Inventory, out string eaten))
                    LastMessage = ItemDisplayNames.Get(eaten) + " 식사 완료";
                else
                    LastMessage = "먹을 음식이 없거나 배부릅니다.";
            }
            if (Input.GetKeyDown(KeyCode.Tab))
                ShowInventoryPanel = !ShowInventoryPanel;
            if (Input.GetKeyDown(KeyCode.M))
                MapModel.IsFullMapOpen = !MapModel.IsFullMapOpen;
            if (Input.GetKeyDown(KeyCode.F5))
                LastMessage = SaveGame() ? "저장 완료" : "저장 실패";
            if (Input.GetKeyDown(KeyCode.F9))
                LastMessage = LoadGame(out bool bak) ? (bak ? "백업에서 복원" : "불러오기 완료") : "저장 데이터 없음";
        }

        public SaveGameV2 CaptureState()
        {
            EnsureInitialized();
            var plotStates = new CropPlotState[_plots.Count];
            for (int i = 0; i < _plots.Count; ++i)
                plotStates[i] = _plots[i].Capture();

            var pickupStates = new IndoorStockEntry[_pickupRemaining.Count];
            int pIdx = 0;
            foreach (var pair in _pickupRemaining)
                pickupStates[pIdx++] = new IndoorStockEntry(pair.Key, pair.Value);

            return new SaveGameV2
            {
                version = 2,
                gardenStep = GetComponent<GardenQuest>()?.Step ?? 0,
                gardenFlags = GetComponent<GardenQuest>()?.Flags ?? 0,
                firstDayStep = GetComponent<FirstDayQuest>()?.Step ?? 0,
                firstDayFlags = GetComponent<FirstDayQuest>()?.Flags ?? 0,
                mapName = mapName,
                homeWay = (int)WorldMap.CurrentHomeWay,
                player = Player.Capture(),
                clock = Clock.Capture(),
                survival = Survival.Capture(),
                inventory = Inventory.Capture(),
                skills = Skills.Capture(),
                cropPlots = plotStates,
                generators = BaseResources.CaptureGenerators(),
                regions = Regions.Capture(),
                foodFreshness = Seasons.CaptureFood(),
                placedBuilds = Building.Capture(),
                baseExpansionLevel = Building.BaseExpansionLevel,
                npcs = Npcs.Capture(),
                relationships = Relationships.Capture(),
                barterOffers = Economy.Capture(),
                economyLastRestockDay = Economy.LastRestockDay,
                discoveredRegions = Exploration.Capture(),
                activeTransport = (int)Exploration.ActiveTransport,
                activeCrises = Crises.Capture(),
                quests = Quests.CaptureQuests(),
                unlockedLore = Quests.CaptureLore(),
                appearance = Appearance.Capture(),
                chronicle = Chronicle.CaptureChronicle(),
                hallOfFame = Chronicle.CaptureHallOfFame(),
                isRetired = Chronicle.IsRetired,
                legacyPoints = Chronicle.LegacyPoints,
                indoorStock = BaseResources.CaptureIndoorStock(),
                pickupRemaining = pickupStates,
                consumedActors = Interaction.CaptureConsumed()
            };
        }

        public bool SaveGame()
        {
            EnsureInitialized();
            SaveGameV2 data = CaptureState();
            if (!ValidateRestoreData(data, out _))
                return false;
            string json = JsonUtility.ToJson(data, true);
            return SaveStorage.TryWriteAtomic(mapName, json, IsValidSaveJson);
        }

        private bool IsValidSaveJson(string rawJson)
        {
            try
            {
                SaveGameV2 parsed = JsonUtility.FromJson<SaveGameV2>(rawJson);
                return ValidateRestoreData(parsed, out _);
            }
            catch
            {
                return false;
            }
        }

        public bool ValidateRestoreData(SaveGameV2 data, out string error)
        {
            error = null;
            if (!SaveStorageService.Validate(data) || !FirstDayQuest.Valid(data.firstDayStep, data.firstDayFlags) ||
                !GardenQuest.Valid(data.firstDayStep,data.gardenStep,data.gardenFlags))
            {
                error = "Invalid save schema or inventory rows.";
                return false;
            }
            if (data.firstDayStep >= 2 && !Array.Exists(data.inventory.bag, x => x.itemId == "MomsDiary" && x.count == 1))
            {
                error = "Missing quest diary.";
                return false;
            }
            if (data.firstDayStep == 5 && data.firstDayFlags == 15 &&
                !Array.Exists(data.inventory.bag, x => x.itemId == "Rice" && x.count > 0))
            {
                error = "Missing reserved rice.";
                return false;
            }
            if (!SkillService.IsValidSnapshot(data.skills))
            {
                error = "Invalid skill snapshot.";
                return false;
            }
            if (data.regions != null && !RegionalGridService.IsValidSnapshot(data.regions))
            {
                error = "Invalid or duplicate regional utility snapshot.";
                return false;
            }
            if (data.foodFreshness != null && !IsValidFoodFreshnessSnapshot(data.foodFreshness))
            {
                error = "Invalid or duplicate food freshness snapshot.";
                return false;
            }
            if (data.baseExpansionLevel < 0)
            {
                error = "Invalid base expansion level.";
                return false;
            }
            if (data.placedBuilds != null &&
                !BaseBuildingService.IsValidSnapshot(data.placedBuilds, data.baseExpansionLevel < 1 ? 1 : data.baseExpansionLevel))
            {
                error = "Invalid or duplicate placed build snapshot.";
                return false;
            }
            if (data.npcs != null && !NpcScheduleService.IsValidSnapshot(data.npcs))
            {
                error = "Invalid or duplicate NPC snapshot.";
                return false;
            }
            if (data.relationships != null && !RelationshipService.IsValidSnapshot(data.relationships))
            {
                error = "Invalid or duplicate relationship snapshot.";
                return false;
            }
            if (data.barterOffers != null && !EconomyService.IsValidSnapshot(data.barterOffers))
            {
                error = "Invalid or duplicate barter offer snapshot.";
                return false;
            }
            if (data.discoveredRegions != null && !ExplorationService.IsValidSnapshot(data.discoveredRegions))
            {
                error = "Invalid or duplicate exploration region snapshot.";
                return false;
            }
            if (data.activeCrises != null && !CrisisEventService.IsValidSnapshot(data.activeCrises))
            {
                error = "Invalid or duplicate crisis event snapshot.";
                return false;
            }
            if (data.quests != null && !QuestStoryService.IsValidSnapshot(data.quests, data.unlockedLore ?? Array.Empty<string>()))
            {
                error = "Invalid or duplicate quest snapshot.";
                return false;
            }
            if (!LegacyChronicleService.IsValidSnapshot(
                data.chronicle ?? Array.Empty<ChronicleEntry>(),
                data.hallOfFame ?? Array.Empty<HallOfFameRecord>(),
                data.legacyPoints))
            {
                error = "Invalid chronicle or legacy points snapshot.";
                return false;
            }
            var available = new HashSet<string>(StringComparer.Ordinal);
            foreach (var plot in _plots)
            {
                string id = plot.State.stableId;
                if (string.IsNullOrWhiteSpace(id) || !available.Add(id))
                {
                    error = $"Invalid or duplicate scene plot ID: {id}";
                    return false;
                }
            }
            // Chloe #1: Allow rooftop planters stored in placedBuilds to satisfy cropPlot IDs on fresh load.
            if (data.placedBuilds != null)
            {
                for (int i = 0; i < data.placedBuilds.Length; ++i)
                {
                    if (data.placedBuilds[i].kind == BuildKind.RooftopPlanter &&
                        !string.IsNullOrWhiteSpace(data.placedBuilds[i].stableId))
                    {
                        available.Add(data.placedBuilds[i].stableId);
                    }
                }
            }
            if (data.cropPlots != null)
            {
                for (int i = 0; i < data.cropPlots.Length; ++i)
                {
                    string savedId = data.cropPlots[i].stableId;
                    if (!available.Remove(savedId))
                    {
                        error = $"Unmatched or duplicate crop plot ID in save: {savedId ?? "<null>"}";
                        return false;
                    }
                }
            }
            return true;
        }

        public bool LoadGame(out bool usedBackup)
        {
            EnsureInitialized();
            usedBackup = false;
            LastLoadError = string.Empty;

            if (!SaveStorage.TryReadValidated(
                mapName,
                raw => JsonUtility.FromJson<SaveGameV2>(raw),
                d => ValidateRestoreData(d, out _),
                out SaveGameV2 data,
                out usedBackup))
            {
                LastLoadError = "No valid primary or backup save found.";
                return false;
            }

            return ApplyValidatedState(data);
        }

        public bool ApplyValidatedState(SaveGameV2 data)
        {
            EnsureInitialized();
            if (!ValidateRestoreData(data, out string err))
            {
                LastLoadError = err;
                return false;
            }

            if (!Inventory.TryRestore(data.inventory))
            {
                LastLoadError = "Inventory restore rejected.";
                return false;
            }

            if (!Skills.TryRestore(data.skills))
            {
                LastLoadError = "Skills restore rejected.";
                return false;
            }

            WorldMap.RestoreHomeWay(data.homeWay);
            Player.Restore(data.player);
            Clock.Restore(data.clock);
            Survival.Restore(data.survival);
            BaseResources.RestoreGenerators(data.generators);
            if (!Regions.TryRestore(data.regions ?? Array.Empty<RegionUtilityState>()))
            {
                LastLoadError = "Regional utility restore rejected.";
                return false;
            }
            if (!Seasons.TryRestoreFood(data.foodFreshness ?? Array.Empty<FoodFreshnessEntry>()))
            {
                LastLoadError = "Food freshness restore rejected.";
                return false;
            }
            if (!Building.TryRestore(data.placedBuilds ?? Array.Empty<PlacedBuildEntry>(),
                data.baseExpansionLevel < 1 ? 1 : data.baseExpansionLevel))
            {
                LastLoadError = "Base building restore rejected.";
                return false;
            }
            if (!Npcs.TryRestore(data.npcs ?? Array.Empty<NpcState>()))
            {
                LastLoadError = "NPC restore rejected.";
                return false;
            }
            if (!Relationships.TryRestore(data.relationships ?? Array.Empty<RelationshipEntry>()))
            {
                LastLoadError = "Relationship restore rejected.";
                return false;
            }
            if (!Economy.TryRestore(data.barterOffers ?? Array.Empty<BarterOffer>()))
            {
                LastLoadError = "Economy restore rejected.";
                return false;
            }
            Economy.SetLastRestockDay(data.economyLastRestockDay);
            if (!Exploration.TryRestore(data.discoveredRegions ?? Array.Empty<RegionDiscoveryEntry>()))
            {
                LastLoadError = "Exploration restore rejected.";
                return false;
            }
            Exploration.ActiveTransport = Enum.IsDefined(typeof(TransportKind), data.activeTransport)
                ? (TransportKind)data.activeTransport
                : TransportKind.Walk;
            if (!Crises.TryRestore(data.activeCrises ?? Array.Empty<ActiveCrisisEntry>()))
            {
                LastLoadError = "Crisis restore rejected.";
                return false;
            }
            var savedQuests = data.quests ?? Array.Empty<QuestStateEntry>();
            // The durable step/flags are authoritative. Drop the old standalone diary and rebuild this entry.
            if (GetComponent<FirstDayQuest>() != null)
                savedQuests = Array.FindAll(savedQuests, q => q.questId != "q_moms_diary" && q.questId != "q_first_day" && q.questId != "q_moms_garden");
            if (!Quests.TryRestore(savedQuests, data.unlockedLore ?? Array.Empty<string>()))
            {
                LastLoadError = "Quest restore rejected.";
                return false;
            }
            var appState = AppearanceService.IsValid(data.appearance)
                ? data.appearance
                : CharacterAppearanceState.Default;
            Appearance.TryRestore(appState);
            if (!Chronicle.TryRestore(
                data.chronicle ?? Array.Empty<ChronicleEntry>(),
                data.hallOfFame ?? Array.Empty<HallOfFameRecord>(),
                data.isRetired,
                data.legacyPoints < 0 ? 0 : data.legacyPoints))
            {
                LastLoadError = "Chronicle restore rejected.";
                return false;
            }
            BaseResources.RestoreIndoorStock(data.indoorStock);

            _pickupRemaining.Clear();
            if (data.pickupRemaining != null)
            {
                for (int i = 0; i < data.pickupRemaining.Length; ++i)
                {
                    var entry = data.pickupRemaining[i];
                    if (!string.IsNullOrEmpty(entry.supplyId))
                        _pickupRemaining[entry.supplyId] = Math.Max(0, entry.remaining);
                }
            }

            Interaction.RestoreConsumed(data.consumedActors);
            SyncPickupVisuals();
            SyncQuestItemVisuals();

            // Chloe #1: Sync runtime RooftopPlanter CropPlotService instances before restoring cropPlots.
            var desiredPlanters = new HashSet<string>(StringComparer.Ordinal);
            if (data.placedBuilds != null)
            {
                for (int i = 0; i < data.placedBuilds.Length; ++i)
                {
                    if (data.placedBuilds[i].kind == BuildKind.RooftopPlanter &&
                        !string.IsNullOrWhiteSpace(data.placedBuilds[i].stableId))
                    {
                        desiredPlanters.Add(data.placedBuilds[i].stableId);
                    }
                }
            }
            for (int i = _plots.Count - 1; i >= 0; --i)
            {
                string id = _plots[i].State.stableId;
                if (_rooftopPlotIds.Contains(id) && !desiredPlanters.Contains(id))
                {
                    _rooftopPlotIds.Remove(id);
                    _plots.RemoveAt(i);
                }
            }
            foreach (string planterId in desiredPlanters)
            {
                bool exists = false;
                for (int i = 0; i < _plots.Count; ++i)
                {
                    if (string.Equals(_plots[i].State.stableId, planterId, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    _rooftopPlotIds.Add(planterId);
                    RegisterPlot(new CropPlotService(planterId));
                }
            }

            // Plots added after the snapshot must not inherit the current session's crops.
            var savedPlots = new Dictionary<string, CropPlotState>(StringComparer.Ordinal);
            foreach (var saved in data.cropPlots ?? Array.Empty<CropPlotState>())
                savedPlots.Add(saved.stableId, saved);
            foreach (var plot in _plots)
            {
                string id = plot.State.stableId;
                plot.Restore(savedPlots.TryGetValue(id, out var saved) ? saved : new CropPlotState(id));
            }

            // Chloe #2: Ensure default NPC/offers/regions/quests exist on older saves without overwriting.
            EnsureDefaultContent();

            // 불러오기 시 클로즈업 상태는 저장하지 않으므로 항상 3인칭 상태로 시작한다.
            if (InspectView.Instance != null)
                InspectView.Instance.ForceReset();
            if (NarrationBar.Instance != null)
                NarrationBar.Instance.ForceClear();

            var playerAdapter = FindFirstObjectByType<PlayerAdapter>();
            if (playerAdapter != null)
            {
                playerAdapter.EnsureInteractionFilter();
                playerAdapter.EnsureSafePositionAfterLoad();
            }

            GetComponent<FirstDayQuest>()?.Restore(data.firstDayStep, data.firstDayFlags);
            GetComponent<GardenQuest>()?.Restore(data.gardenStep);
            LastLoadError = string.Empty;
            return true;
        }

        private static bool HasUniqueIds<T>(T[] items, Func<T, string> selector)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < items.Length; ++i)
            {
                string id = selector(items[i]);
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                    return false;
            }
            return true;
        }

        public static bool IsValidFoodFreshnessSnapshot(FoodFreshnessEntry[] snapshot)
        {
            if (snapshot == null)
                return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; ++i)
            {
                var e = snapshot[i];
                if (string.IsNullOrWhiteSpace(e.stackKey) || string.IsNullOrWhiteSpace(e.itemId) ||
                    !seen.Add(e.stackKey) || e.freshness < 0f || e.freshness > 1f)
                {
                    return false;
                }
            }
            return true;
        }

        public string GetCurrentRegionId()
        {
            var zone = WorldMap.GetZoneAt(Player.Position);
            return zone != null ? zone.ZoneId : "outdoor";
        }

        private void ConfigureDefaultRegions()
        {
            Regions.RegisterRegion("outdoor", gridPowerOn: false, gridWaterOn: false, solarCapacityKw: 0f, batteryCapacityKwh: 0f);
            Regions.RegisterRegion("lobby", gridPowerOn: false, gridWaterOn: false, solarCapacityKw: 0f, batteryCapacityKwh: 2f);
            Regions.RegisterRegion("home202", gridPowerOn: false, gridWaterOn: true, solarCapacityKw: 2.0f, batteryCapacityKwh: 4.0f);
        }

        private void ConfigureDefaultWorldZones()
        {
            if (WorldMap.Zones.Count > 0)
                return;

            WorldMap.Zones.Add(new ZoneDef("lobby", "거점 로비", true, new Vec3(-6f, -1f, -20f), new Vec3(6f, 2.5f, -10f)));
            WorldMap.Zones.Add(new ZoneDef("home202", "202동 202호", true, new Vec3(-6f, 2.5f, -20f), new Vec3(6f, 7f, -10f)));
            WorldMap.Landmarks.Add(new MapLandmark("home", "거점 입구", new Vec3(0f, 1f, -4.5f)));
            WorldMap.Landmarks.Add(new MapLandmark("crop", "텃밭", new Vec3(0f, 0.15f, 4f)));
            WorldMap.Landmarks.Add(new MapLandmark("gen", "발전기", new Vec3(3.5f, 0.5f, -2.5f)));
        }

        private void SyncPickupVisuals()
        {
            var pickups = FindObjectsByType<PickupAdapter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < pickups.Length; ++i)
            {
                var p = pickups[i];
                if (p == null || p.session != this)
                    continue;

                p.RestoreCount(Interaction.IsConsumed(p.TargetId) ? 0 :
                    _pickupRemaining.TryGetValue(p.TargetId, out int rem) ? rem : (int?)null);
            }
        }

        private void SyncQuestItemVisuals()
        {
            var items = FindObjectsByType<QuestItemAdapter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < items.Length; ++i)
            {
                var q = items[i];
                if (q == null || q.session != this)
                    continue;
                q.gameObject.SetActive(!Interaction.IsConsumed(q.TargetId));
            }
        }

        private static WeatherKind ToSurvivalWeather(WorldWeather w)
        {
            switch (w)
            {
                case WorldWeather.Cloudy: return WeatherKind.Cloudy;
                case WorldWeather.Rain: return WeatherKind.Rain;
                case WorldWeather.Cold: return WeatherKind.Cold;
                default: return WeatherKind.Clear;
            }
        }
    }
}

