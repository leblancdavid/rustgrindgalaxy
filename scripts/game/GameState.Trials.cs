using Godot;
using System;
using System.IO;
using System.Text.Json;
using File = System.IO.File;

public sealed class TrialRecord
{
    internal const int LimitSeconds = 300;
    internal static int MaxTicks => LimitSeconds * Engine.PhysicsTicksPerSecond;
    public int Day { get; set; }
    public int Ticks { get; set; }
    public int TickRate { get; set; } = 60; // Original slots used the default physics rate.
    public bool ExpandedRoute { get; set; }
    public bool NewCrossings { get; set; }
    public bool MineralRails { get; set; }
    internal double Seconds => (double)Ticks/TickRate;
    public Guid Recording { get; set; }
    internal bool Valid => Day>=0 && Day<=DateOnly.MaxValue.DayNumber && Ticks>0 && TickRate is >0 and <=1000 &&
        Seconds<=LimitSeconds && Recording!=Guid.Empty && (!NewCrossings || ExpandedRoute) && (!MineralRails || NewCrossings);
}

public partial class GameState
{
    // Only the disposable Arcade fixture supplies a date. Live games check
    // UTC again at launch, even if the ship has been open since yesterday.
    internal static int? SmokeDay { get; set; }
    internal static int Today => Smoke && OS.IsDebugBuild() && SmokeDay is int day
        ? day : DateOnly.FromDateTime(DateTime.UtcNow).DayNumber;

    internal static DiscoveryRecord DailySite(int day)
    {
        var mineral = MineralWheel.Order[day % MineralWheel.Order.Count];
        return new DiscoveryRecord {
            Seed = (long)day*7919, DestinationType = DestinationType.Planet,
            PrimaryMineral = mineral, SecondaryMineral = MineralWheel.Neighbor(mineral,true),
            EnvironmentTheme = (EnvironmentTheme)(day%Enum.GetValues<EnvironmentTheme>().Length), DifficultyTier = 1
        };
    }

    internal string Repaint(int paint,int trail)
    {
        if (Math.Min(paint,trail)<0 || Math.Max(paint,trail)>=Data.Style.Available) return "Finish more mastery challenges.";
        return SaveShipChange(() => { Data.Style.Paint = paint; Data.Style.Trail = trail; },"Colors applied.");
    }

    // Solo trials reuse the race clock, respawns and collision geometry.
    // They have no contract, visit, drops, campaign time or style payout.
    internal bool StartTrial(DiscoveryRecord site = null,int index = 0)
    {
        if (ActiveMission!=null || _unreadable || SaveError.Length>0) return false;
        int day = Today;
        bool daily = site==null;
        if (!daily)
        {
            site = GetDiscovery(site.Id);
            if (site?.Areas==null || !CanLand(site,index) || site.Areas[index].Clears==0) return false;
        }
        var area = site?.Areas[index];
        var record = daily ? Data.Daily?.Day==day ? Data.Daily : null : area.Trial;
        site ??= DailySite(day);
        long seed = area?.TrialSeed ?? (site.Seed ^ index*7919);
        var run = _generator.CreateMissionRun(site,seed);
        bool training = area?.TrialOpening==true;
        // Older recordings can predate regional passages or use the flat gravity pocket.
        run.Route = new MissionRoute(site,seed,training,area?.Goal ?? MissionGoal.Extraction,index,area?.TrialSignal ?? 0,
            biomePassages:area?.TrialBiomePassages ?? record?.ExpandedRoute ?? true,gravityDrop:area?.TrialGravityDrop ?? true,
            expanded:area?.TrialExpandedRoute ?? record?.ExpandedRoute ?? true,
            newCrossings:area?.TrialNewCrossings ?? record?.NewCrossings ?? true,
            mineralRails:area?.TrialMineralRails ?? record?.MineralRails ?? true);
        run.Sector = site.Sector;
        run.GravityScale = training ? 1 : run.GravityScale*(site.Sector==1 ? .85f : 1);
        run.Modifiers.Clear();
        run.Practice = true;
        run.Power = Power;
        run.MissionTitle = daily ? $"Daily sprint  /  {DateOnly.FromDayNumber(day):dd MMM yyyy}" :
            $"{SiteLabels()[site]}  /  {index+1:00}";
        string slot = daily ? "daily" : $"{Data.Discoveries.IndexOf(site)}-{index}";
        var race = new GhostRace { Solo = true, Day = daily ? day : 0, Area = area, Index = index, Seed = seed,
            Path = ProjectSettings.GlobalizePath($"{SavePath}.{slot}.ghost"),
            PersonalBest = record };
        if (record is { Valid:true } && record.TickRate==Engine.PhysicsTicksPerSecond) race.Load(record);
        run.Race = race;
        ActiveMission = run;
        return true;
    }

    internal bool RetryTrial()
    {
        if (ActiveMission?.Race is not { Solo:true } race || SaveError.Length>0) return false;
        var previous = ActiveMission;
        var site = race.Area==null ? null : GetDiscovery(previous.DiscoveryId);
        if (site==null && race.Area!=null) return false;
        EndPractice();
        if (!StartTrial(site,race.Index))
        {
            ActiveMission = previous;
            return false;
        }
        // After midnight, show the new course before starting its countdown.
        ActiveMission!.Race!.AutoStart = race.Day==ActiveMission.Race.Day;
        return true;
    }

    internal string FinishTrial(GhostRace race,int ticks)
    {
        if (ActiveMission?.Race!=race || !race.Solo || ticks<=0) return "Time expired";
        if (race.PersonalBest is { } best)
        {
            long difference = (long)ticks*best.TickRate - (long)best.Ticks*Engine.PhysicsTicksPerSecond;
            if (difference>=0) return difference==0 ? "Matched best" : "Finished";
        }
        if (ticks>TrialRecord.MaxTicks || race.Trace.Count!=ticks+1) return "Recording unavailable";
        var record = new TrialRecord { Ticks = ticks, TickRate = Engine.PhysicsTicksPerSecond, Day = race.Day,
            ExpandedRoute = ActiveMission.Route.Expanded, NewCrossings = ActiveMission.Route.NewCrossings,
            MineralRails = ActiveMission.Route.MineralRails, Recording = Guid.NewGuid() };
        string before = JsonSerializer.Serialize(Data);
        if (race.Area!=null) race.Area.Trial = record;
        else Data.Daily = record;
        CommitShipChange(before,"Personal best",null);
        if (SaveError.Length>0) return "Record save failed";
        // Save the time even if the larger recording cannot be written. The
        // new GUID prevents any old file being played against this time.
        try
        {
            race.Write(record);
            File.Move(race.Path+".tmp",race.Path,true);
            return "New personal best";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save ghost: {ex.Message}");
            return "Personal best saved · Ghost unavailable";
        }
    }
}
