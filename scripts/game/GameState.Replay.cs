using Godot;
using System;
using System.Linq;
using System.Text.Json;
using File = System.IO.File;

public partial class GameState
{
    private sealed record Launch(GameData Campaign, string Site, MissionGoal Goal, long Seed, int Area = -1);
    private static string CapturePath(bool smoke) =>
        ProjectSettings.GlobalizePath(smoke ? "user://smoke-launch.json" : "user://last-launch.json");

    internal void CaptureLaunch(MissionRunData run)
    {
        if (Data.CampaignVersion != 1) return;
        var path = CapturePath(Smoke);
        var launch = new Launch(Data, run.DiscoveryId, run.Goal, run.RunSeed, run.AreaIndex);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(launch));
        File.Move(path + ".tmp", path, true);
    }

    // The replay script runs only with isolated smoke saves and settings.
    public bool PrepareReplay(bool last, string seedText, bool testCapture = false)
    {
        if (!OS.IsDebugBuild() || !Smoke || LegacyFixture || ActiveMission != null || _unreadable) return false;
        try
        {
            long? seed = seedText.Length == 0 ? null : long.Parse(seedText, System.Globalization.CultureInfo.InvariantCulture);
            Launch launch;
            if (last)
            {
                launch = JsonSerializer.Deserialize<Launch>(File.ReadAllText(CapturePath(testCapture)))!;
            }
            else
            {
                if (seed == null) return false;
                var campaign = FreshCampaign();
                campaign.CompletedMissionCount = 1;
                var site = new DiscoveryRecord { Id = "benchmark", DisplayName = "Test planet", Seed = 57,
                    DestinationType = DestinationType.Planet, EnvironmentTheme = EnvironmentTheme.Rocky,
                    ProbeTier = ProbeTier.Survey, PrimaryMineral = MineralType.Azure, SecondaryMineral = MineralType.Umbra };
                Campaign.Survey(campaign, site, 100);
                campaign.Discoveries.Add(site);
                launch = new(campaign, site.Id, MissionGoal.Extraction, seed.Value);
            }
            var data = ValidateSlot(launch.Campaign);
            var destination = data.Discoveries.Single(d => d.Id == launch.Site);
            if (data.CampaignVersion != 1 || !Enum.IsDefined(launch.Goal) || destination.DifficultyTier is < 1 or > 5)
                return false;
            if (launch.Area < -1 || launch.Area >= Campaign.VisibleAreas(data,destination) ||
                launch.Area >= 0 && destination.Areas[launch.Area].CurrentGoal != launch.Goal) return false;
            Data = data;
            EnsureRecoveredMineralKeys();
            LastMissionResult = null;
            GearFound = 0;
            ActiveMission = BuildRun(destination, launch.Goal, launch.Area, seed ?? launch.Seed);
            GD.Print($"Replay: {destination.DisplayName} / {launch.Goal} / seed {ActiveMission.RunSeed}");
            return true;
        }
        catch (Exception error)
        {
            GD.PushError($"Could not load replay: {error.Message}");
            return false;
        }
    }
}
