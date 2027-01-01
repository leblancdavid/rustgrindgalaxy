using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public partial class GameState : Node
{
    public static readonly bool Smoke = OS.GetCmdlineUserArgs().Contains("--mission-smoke");
    public int Slot { get; private set; } = 1;
    private static string PathFor(int slot) => "user://" + (Smoke ? "mission-smoke" : "savegame")
        + (slot == 1 ? "" : $"-{slot}") + ".json";
    private string SavePath => PathFor(Slot);
    public GameSettings Settings { get; } = new();
    public GameAudio Sounds { get; } = new() { Name = "Sounds" };

    public (long Time, string Summary) Preview(int slot)
    {
        return PreviewFile(PathFor(slot));
    }

    private (long Time, string Summary) PreviewFile(string path)
    {
        if (!FileAccess.FileExists(path)) return (0, "Empty");
        try
        {
            var data = ReadSlot(path);
            var date = System.IO.File.GetLastWriteTimeUtc(ProjectSettings.GlobalizePath(path));
            string clears = data.CompletedMissionCount == 1 ? "1 extraction" : $"{data.CompletedMissionCount} extractions";
            string progress = data.ProloguePending ? "Rill   ·   Tutorial" : $"{Campaign.Sectors[data.Sector]}   ·   {clears}";
            return (date.Ticks, $"{progress}   ·   {date.ToLocalTime():g}");
        }
        catch (Exception) { return (-1, "Unreadable · file protected"); }
    }

    internal (long Time,string Summary) Backup(int slot) => PreviewFile(PathFor(slot)+".previous");

    internal bool RestoreBackup(int slot,long expectedTime)
    {
        if (slot is <1 or >3 || ActiveMission!=null || expectedTime<=0 || Preview(slot).Time>=0 ||
            Backup(slot).Time!=expectedTime) return false;
        var path = ProjectSettings.GlobalizePath(PathFor(slot));
        try
        {
            // Keep both the known-good backup and the damaged bytes. Validate
            // the exact copy we will promote before changing the live slot.
            System.IO.File.Copy(path+".previous",path+".restore",true);
            ReadSlot(path+".restore");
            if (Preview(slot).Time>=0) return false;
            System.IO.File.Replace(path+".restore",path,$"{path}.{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.damaged");
            return OpenSlot(slot,false,0);
        }
        catch (Exception error)
        {
            GD.PushWarning($"Could not restore slot: {error.Message}");
            return false;
        }
    }

    public bool OpenSlot(int slot, bool create, long expectedTime)
    {
        if (slot is < 1 or > 3 || ActiveMission != null) return false;
        if (create && Preview(slot).Time != expectedTime)
        {
            SaveError = "This slot changed. Go back and select it again.";
            return false;
        }
        Slot = slot;
        GearFound = 0;
        LastMissionResult = null;
        SaveError = "";
        _unreadable = false;
        if (!FileAccess.FileExists(SavePath))
        {
            if (!create) return false;
            Data = FreshCampaign(prologue:true);
            SaveData();
        }
        else
        {
            LoadData();
            if (create && !StartNewCampaign()) return false;
        }
        EnsureRecoveredMineralKeys();
        return SaveError.Length == 0;
    }

    public bool SaveCampaign(bool abandon = false)
    {
        if (!abandon || ActiveMission == null) SaveData();
        else
        {
            var mission = ActiveMission;
            FailActiveMission();
            if (SaveError.Length > 0)
            {
                ActiveMission = mission;
                Data.FailedMissionCount--;
                Data.RideSeconds -= mission.RideSeconds;
                LastMissionResult = null;
            }
        }
        return SaveError.Length == 0;
    }

    private readonly DiscoveryGenerator _generator = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
    };

    public GameData Data { get; private set; } = new();
    public string SaveError { get; private set; } = "";
    private bool _unreadable;
    public int GearFound { get; private set; }

    // A missing binding inherits the starter (including in older presets). An
    // explicit empty binding keeps a slot the player cleared empty on reload.
    private const string EmptyBinding = "";

    public PlayerLoadout Loadout()
    {
        ModuleInstance Equipped(ModuleType type)
        {
            if (Data.Equipped.TryGetValue(type,out var id))
                return id == EmptyBinding ? null : FindGear(id)?.Build();
            return type == ModuleType.Ollie ? BasicJump() : Data.StarterTricks.FirstOrDefault(g => g.Type == type)?.Build();
        }
        bool fullKit = Data.CampaignVersion == 0;
        var kit = new PlayerLoadout(Equipped(ModuleType.Ollie),Equipped(ModuleType.Grind),Equipped(ModuleType.Flip),
            fullKit ? Equipped(ModuleType.Grab) : null,Equipped(ModuleType.Ultimate));
        if (fullKit) kit.BindTrick(3,FindGear("starter-Varial").Build());
        foreach (var (key,id) in Data.TrickKeys)
        {
            if (key is < 1 or > PlayerLoadout.TrickCount) continue;
            if (id == EmptyBinding) kit.ClearTrick(key);
            else if (FindGear(id) is { Type: ModuleType.Flip or ModuleType.Grab } gear) kit.BindTrick(key,gear.Build());
        }
        foreach (var slot in RiderGear.Slots)
            if (Data.Equipped.TryGetValue(slot,out var id) && FindGear(id) is { Gear: not null } piece)
                kit.Wear(piece.Build());
        if (ActiveMission?.Prologue == true)
            kit.BindTrick(2, TrickModule.PracticeSample(ModuleType.Grab,0));
        return kit;
    }

    public ModuleInstance BasicJump() => Data.CampaignVersion == 0 ? ModuleGenerator.CreateStarterLoadout().Ollie :
        new ModuleInstance("starter-Ollie", ModuleType.Ollie, ModuleRarity.Common, Array.Empty<RolledModuleProperty>(), "Ollie");

    public void Equip(ModuleInstance item, int key = 1)
    {
        if (ActiveMission != null || _unreadable) return;
        if (item.ModuleType is ModuleType.Flip or ModuleType.Grab)
        {
            if (key is < 1 or > PlayerLoadout.TrickCount || FindGear(item.InstanceId)?.Type != item.ModuleType) return;
            SaveShipChange(() => Data.TrickKeys[key] = item.InstanceId, "Equipped.");
        }
        else if (Data.Inventory.Any(i => i.Id == item.InstanceId && i.Type == item.ModuleType))
            SaveShipChange(() => Data.Equipped[item.ModuleType] = item.InstanceId, "Equipped.");
        else if (item.InstanceId == $"starter-{item.ModuleType}")
            SaveShipChange(() => Data.Equipped.Remove(item.ModuleType), "Equipped.");
    }

    private static bool IsEquipped(PlayerLoadout kit, ModuleInstance item, int key) =>
        (item.ModuleType is ModuleType.Flip or ModuleType.Grab ? kit.TrickFor(key) : kit.GetModule(item.ModuleType))
        ?.InstanceId == item.InstanceId;

    internal void Unequip(ModuleInstance item, int key = 1)
    {
        if (ActiveMission != null || _unreadable || !IsEquipped(Loadout(),item,key)) return;
        if (item.Gear != null) SaveShipChange(() => Data.Equipped.Remove(item.ModuleType),"Unequipped.");
        else if (item.ModuleType is ModuleType.Flip or ModuleType.Grab)
            SaveShipChange(() => Data.TrickKeys[key] = EmptyBinding,"Unequipped.");
        else SaveShipChange(() => Data.Equipped[item.ModuleType] = EmptyBinding,"Unequipped.");
    }

    internal bool EquipForRide(PlayerController rider, ModuleInstance item, int key, bool remove)
    {
        if (_unreadable || ActiveMission is not { Practice:false, ArrivalPending:false } run ||
            rider.Loadout is not { } kit || rider.IsDead || rider.CanProcess()) return false;
        var type = item.ModuleType;
        var owned = FindGear(item.InstanceId) ?? run.Cargo.FirstOrDefault(g => g.Id == item.InstanceId);
        var module = owned?.Build() ?? (item.InstanceId == "starter-Ollie" ? BasicJump() : null);
        if (module == null || module.ModuleType != type) return false;
        if (remove && !IsEquipped(kit,item,key)) return false;
        if (type is ModuleType.Flip or ModuleType.Grab)
        {
            if (key is < 1 or > PlayerLoadout.TrickCount) return false;
            run.TrickChanges[key] = remove ? EmptyBinding : module.InstanceId;
        }
        else if (remove) run.EquipmentChanges[type] = RiderGear.Supports(type) ? null : EmptyBinding;
        else run.EquipmentChanges[type] = owned == null || Data.StarterTricks.Contains(owned) ? null : module.InstanceId;
        rider.SwapLoadout(remove ? kit.WithoutModule(type,key) : kit.WithModule(module,key));
        Sounds.Play(GameAudio.Cue.Equip);
        return true;
    }

    public void AwardGear(GearItem gear)
    {
        if (ActiveMission == null || ActiveMission.Practice) return;
        Data.Inventory.Add(gear);
        GearFound++;
        SaveData();
    }

    public MissionRunData? ActiveMission { get; private set; }

    public bool StartPractice()
    {
        if (ActiveMission != null || _unreadable) return false;
        var run = MissionRunData.CreateFallback();
        run.Practice = true;
        run.MissionTitle = "Training deck";
        run.Power = Campaign.Rating(Data,Loadout());
        var segments = run.Route.Segments;
        segments.Clear();
        var flat = new MissionRoute.Segment(Biome.Industrial,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false);
        segments.Add(flat);
        foreach (var tile in TraversalTile.Lines.First(line => line.Length == 2))
            segments.Add(new(flat.Zone,tile.Name,tile.Floor,false,tile));
        segments.Add(flat with { Wall = true });
        ActiveMission = run;
        return true;
    }

    public void EndPractice()
    {
        if (ActiveMission?.Practice == true) ActiveMission = null;
    }

    internal bool StartRace()
    {
        if (!StartPractice()) return false;
        var run = ActiveMission!;
        run.Race = new GhostRace();
        run.MissionTitle = "Ghost race";
        run.RunSeed = 731;
        return true;
    }

    public MissionResultData? LastMissionResult { get; private set; }

    // Update binding labels before the ship or mission consumes the menu shortcut.
    private void OnWindowInput(InputEvent e) => Settings.Device(e);

    public override void _Ready()
    {
        AddChild(Sounds);
        Settings.Initialize(GetWindow());
        GetWindow().WindowInput += OnWindowInput;
        LoadData();
        EnsureRecoveredMineralKeys();
    }

    public override void _ExitTree() => GetWindow().WindowInput -= OnWindowInput;

    public IReadOnlyList<DiscoveryRecord> GetDiscoveries()
    {
        return Data.Discoveries
            .OrderByDescending(discovery => discovery.CreatedAtUnix)
            .ToList();
    }

    public DiscoveryRecord? GenerateDiscovery(ProbeTier probeTier) => Probe(probeTier,null,null);

    internal DiscoveryRecord? Probe(ProbeTier probeTier, DestinationType? alternate, MineralType? target)
    {
        if (_unreadable || ActiveMission != null || !Enum.IsDefined(probeTier)) return null;
        if ((alternate!=null || target!=null) && (FullKit || Data.CompletedMissionCount==0 || probeTier==ProbeTier.Basic)) return null;
        if (alternate is not (null or DestinationType.AbandonedShip or DestinationType.AbandonedStation) ||
            target is { } mineral && (probeTier!=ProbeTier.DeepScan || !Enum.IsDefined(mineral))) return null;
        int price = Campaign.ProbeCost(Data,probeTier);
        if (Data.Scrap < price) return null;
        var (destination, pair) = Campaign.NextDestination(Data);
        var discovery = _generator.GenerateDiscovery(probeTier,alternate ?? destination,pair,Data.Sector,target);
        if (Data.CampaignVersion > 0)
        {
            Campaign.Survey(Data, discovery, Power);
        }
        SaveShipChange(() =>
        {
            Data.Scrap -= price;
            Data.Discoveries.Add(discovery);
            Data.ProbeLaunchCount++;
        }, "Discovered.", GameAudio.Cue.Probe);
        return Data.Discoveries.Contains(discovery) ? discovery : null;
    }

    public DiscoveryRecord? GetDiscovery(string discoveryId)
    {
        return Data.Discoveries.FirstOrDefault(discovery => discovery.Id == discoveryId);
    }

    // Only the isolated full-kit fixture addresses goals directly. A campaign launch
    // always resolves a coordinate against the saved chart, including on a retry.
    public bool PrepareMission(string discoveryId, int areaIndex = 0)
    {
        var discovery = GetDiscovery(discoveryId);
        if (discovery == null || _unreadable || ActiveMission != null || !CanLand(discovery,areaIndex)) return false;

        var goal = FullKit ? (MissionGoal)areaIndex : Data.CompletedMissionCount == 0
            ? MissionGoal.Extraction : discovery.Areas[areaIndex].CurrentGoal;
        GearFound = 0;
        ActiveMission = BuildRun(discovery,goal,FullKit ? -1 : areaIndex);
        ActiveMission.ArrivalPending = true;
        return !FullKit || ConfirmLanding();
    }

    internal void CancelLaunch()
    {
        if (ActiveMission is { ArrivalPending:true }) ActiveMission = null;
    }

    private MissionRunData BuildRun(DiscoveryRecord discovery, MissionGoal goal, int areaIndex, long? seed = null)
    {
        var run = _generator.CreateMissionRun(discovery, seed);
        run.Goal = goal;
        run.AreaIndex = areaIndex;
        if (Data.CampaignVersion > 0) BeginContract(discovery, run);
        run.Route = new MissionRoute(discovery,run.RunSeed,run.Opening,goal,Math.Max(0,areaIndex),run.SignalSteps,run.OnApproach);
        if (!FullKit) run.RobotColors = run.Route.Owner?.Paint;
        return run;
    }

    public enum Upgrade { Hull, Ollie }
    public const int MaxLevel = 5;
    public int Level(Upgrade upgrade) => upgrade == Upgrade.Hull ? Data.HullLevel : Data.OllieLevel;
    public int Cost(Upgrade upgrade) => Campaign.UpgradeCost(Level(upgrade));
    public bool CanUpgrade(Upgrade upgrade) => ActiveMission == null && Level(upgrade) < MaxLevel
        && Data.Scrap + Data.TotalMinerals >= Cost(upgrade);

    public void Purchase(Upgrade upgrade)
    {
        if (!Enum.IsDefined(upgrade) || !CanUpgrade(upgrade)) return;
        SaveShipChange(() => ApplyUpgrade(upgrade), "Upgraded.");
    }

    private void ApplyUpgrade(Upgrade upgrade)
    {
        var spent = Math.Min(Cost(upgrade), Data.Scrap);
        Data.Scrap -= spent;
        SpendMinerals(Cost(upgrade) - spent);
        if (upgrade == Upgrade.Hull) Data.HullLevel++;
        else Data.OllieLevel++;
    }

    public void CompleteActiveMission(IReadOnlyDictionary<MineralType, int> collectedMinerals, int scrap)
    {
        if (ActiveMission?.Practice == true) { EndPractice(); return; }
        if (ActiveMission == null || ActiveMission.ArrivalPending)
        {
            return;
        }

        int bonus = collectedMinerals.Values.Sum() > 0 ? ActiveMission.MineralBonus : 0;
        if (ActiveMission.ExplorationReward) bonus += Campaign.ExplorationMinerals;
        if (bonus > 0)
        {
            var hauled = new Dictionary<MineralType,int>(collectedMinerals);
            var primary = ActiveMission.PrimaryMineral;
            hauled[primary] = hauled.GetValueOrDefault(primary) + bonus;
            collectedMinerals = hauled;
        }
        LastMissionResult = CreateMissionResult(true, collectedMinerals);
        LastMissionResult.PrimaryMineral = ActiveMission.PrimaryMineral;
        LastMissionResult.MineralBonus = bonus;
        LastMissionResult.ScrapReward = ActiveMission.Reward;
        LastMissionResult.Scrap = scrap + ActiveMission.Reward;
        Data.Scrap += LastMissionResult.Scrap;

        foreach (var entry in collectedMinerals)
        {
            var key = entry.Key;
            Data.RecoveredMinerals[key] = Data.RecoveredMinerals.GetValueOrDefault(key) + entry.Value;
        }

        if (Data.CampaignVersion > 0) SettleContract(ActiveMission, LastMissionResult);
        foreach (var (key,id) in ActiveMission.TrickChanges) Data.TrickKeys[key] = id;
        foreach (var (slot,id) in ActiveMission.EquipmentChanges)
        {
            if (id == null) Data.Equipped.Remove(slot);
            else Data.Equipped[slot] = id;
        }
        Data.CompletedMissionCount += 1;
        Data.RideSeconds += ActiveMission.RideSeconds;
        ActiveMission = null;
        SaveData();
    }

    public void FailActiveMission()
    {
        if (ActiveMission?.Practice == true) { EndPractice(); return; }
        if (ActiveMission is { ArrivalPending:true }) { CancelLaunch(); return; }
        if (ActiveMission == null)
        {
            return;
        }

        LastMissionResult = CreateMissionResult(false, new Dictionary<MineralType, int>());

        Data.FailedMissionCount += 1;
        Data.RideSeconds += ActiveMission.RideSeconds;
        ActiveMission = null;
        SaveData();
    }

    public void ClearLastMissionResult()
    {
        LastMissionResult = null;
    }

    // GDScript counters are limited to signed 64-bit integers. Purchases and
    // receipts use the exact balance, including very high Chromatic ranks.
    public long GetTotalRecoveredMinerals() => (long)System.Numerics.BigInteger.Min(long.MaxValue,Data.TotalMinerals);

    public string GetRecoveredMineralSummary()
    {
        EnsureRecoveredMineralKeys();

        var parts = Data.RecoveredMinerals
            .Where(entry => entry.Value > 0)
            .Select(entry => $"{entry.Key}:{entry.Value}")
            .ToList();

        return parts.Count > 0 ? string.Join(" ", parts) : "None";
    }

    private GameData ReadSlot(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return ValidateSlot(JsonSerializer.Deserialize<GameData>(file.GetAsText(), _jsonOptions) ?? throw new JsonException());
    }

    private static GameData ValidateSlot(GameData data)
    {
        if (data.Style?.IsValid()!=true || data.Daily is { Valid:false } or { Day:0 } ||
            data.Inventory == null || data.Equipped == null || data.Discoveries == null || data.RecoveredMinerals == null ||
            data.ExpeditionDestination == null ||
            data.CampaignVersion is < 0 or > 1 || data.Sector is < 0 or > Campaign.Last ||
            data.Objective is < 0 or > Campaign.Objectives || data.Prestige < 0 || data.Medals == null ||
            data.ProbeLaunchCount < 0 || data.Scrap < 0 || data.CompletedMissionCount < 0 ||
            data.Discoveries.Any(site => site == null || site.Sector is < 0 or > Campaign.Last || string.IsNullOrWhiteSpace(site.Id) ||
                site.DifficultyTier is < 1 or > 5 || !Enum.IsDefined(site.EnvironmentTheme) || !Enum.IsDefined(site.ProbeTier) ||
                !Enum.IsDefined(site.DestinationType) || !Enum.IsDefined(site.PrimaryMineral) ||
                !Enum.IsDefined(site.SecondaryMineral)) ||
            data.Discoveries.DistinctBy(site => site.Id).Count() != data.Discoveries.Count)
            throw new JsonException("Invalid campaign progress.");
        if (data.CampaignVersion > 0) ValidateCharts(data);
        ValidateEquipment(data);
        bool ValidBindings(Dictionary<ModuleType,string> equipment, Dictionary<int,string> keys)
        {
            if (equipment == null || keys == null) return false;
            // Retire the old fourth binding in both the live kit and presets. The item stays in storage.
            bool AirTrick(string id) => data.Inventory.Concat(data.StarterTricks)
                .Any(g => g.Id == id && g.Type is ModuleType.Grab or ModuleType.Flip);
            if (keys.Remove(4, out var fourth) && !AirTrick(fourth)) return false;
            return keys.All(k => k.Key is >= 1 and <= PlayerLoadout.TrickCount && (k.Value == EmptyBinding || AirTrick(k.Value))) &&
                equipment.All(k => k.Key is not (ModuleType.Flip or ModuleType.Grab) &&
                    (k.Value == EmptyBinding ? k.Key is ModuleType.Ollie or ModuleType.Grind or ModuleType.Ultimate :
                        data.Inventory.Any(g => g.Id == k.Value && g.Type == k.Key)));
        }
        if (!ValidBindings(data.Equipped,data.TrickKeys) || data.Favorites == null || data.Locked == null ||
            data.Presets == null || data.Presets.Any(p => p.Key is < 1 or > 5 || p.Value == null ||
                !ValidBindings(p.Value.Equipment,p.Value.Keys)))
            throw new JsonException("Invalid equipment bindings.");
        return data;
    }

    private void LoadData()
    {
        if (FileAccess.FileExists(SavePath) == false)
        {
            Data = LegacyFixture ? new GameData() : FreshCampaign();
            if (Smoke) SaveData();
            return;
        }

        try
        {
            Data = ReadSlot(SavePath);
            if (!LegacyFixture && Data.CampaignVersion == 0)
            {
                Data.CampaignVersion = 1;
                Data.TrickKeys.TryAdd(2, "starter-Grab");
                Data.TrickKeys.TryAdd(3, "starter-Varial");
                foreach (var site in Data.Discoveries) Campaign.Survey(Data, site, Power);
                foreach (var site in Data.Discoveries) site.Areas = null;
                ValidateCharts(Data);
            }
            _unreadable = false;
            SaveError = "";
        }
        catch (Exception exception)
        {
            GD.PushWarning($"Failed to load save data: {exception.Message}");
            _unreadable = true;
            SaveError = $"Slot {Slot} unreadable. Original file protected.";
            Data = new GameData();
        }
    }

    private void SaveData()
    {
        if (_unreadable) return;
        EnsureRecoveredMineralKeys();

        try
        {
            var json = JsonSerializer.Serialize(Data, _jsonOptions);
            var path = ProjectSettings.GlobalizePath(SavePath);
            System.IO.File.WriteAllText(path + ".tmp", json);
            if (System.IO.File.Exists(path)) System.IO.File.Replace(path+".tmp",path,path+".previous");
            else System.IO.File.Move(path+".tmp",path);
            SaveError = "";
        }
        catch (Exception exception)
        {
            GD.PushWarning($"Failed to save data: {exception.Message}");
            SaveError = "Progress in memory only. Check disk space and try saving again.";
        }
    }

    private void EnsureRecoveredMineralKeys()
    {
        foreach (var mineral in Enum.GetValues<MineralType>())
            Data.RecoveredMinerals.TryAdd(mineral,0);
    }

    private MissionResultData CreateMissionResult(bool succeeded, IReadOnlyDictionary<MineralType, int> collectedMinerals)
    {
        var mission = ActiveMission ?? MissionRunData.CreateFallback();
        var dictionary = collectedMinerals.ToDictionary(entry => entry.Key.ToString(), entry => entry.Value);

        return new MissionResultData
        {
            Succeeded = succeeded,
            DiscoveryId = mission.DiscoveryId,
            AreaIndex = mission.AreaIndex,
            StageLabel = mission.StageLabel,
            Style = mission.Style,
            MissionTitle = $"{mission.MissionTitle}  /  {MissionRoute.Goals[(int)mission.Goal]}",
            ThemeLabel = mission.ThemeLabel,
            DifficultyTier = mission.DifficultyTier,
            MaterialTarget = mission.MaterialTarget,
            TotalCollected = collectedMinerals.Values.Sum(),
            Modifiers = new List<MissionModifierType>(mission.Modifiers),
            CollectedMinerals = dictionary,
        };
    }
}
