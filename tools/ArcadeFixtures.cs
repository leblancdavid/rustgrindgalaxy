using Godot;
using System;
using System.Linq;
using System.Text.Json;

public partial class ArcadeFixtures : Node
{
    public void Vibration(bool enabled)
    {
        if (GameState.Smoke) GetNode<GameState>("/root/GameState").Settings.Vibration = enabled;
    }

    public void SprintDay(int day)
    {
        if (GameState.Smoke && day>0 && day<=DateOnly.MaxValue.DayNumber) GameState.SmokeDay = day;
    }

    public bool CheckDailyCourses()
    {
        if (!GameState.Smoke) return false;
        const string prefix = "--sprint-date=";
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (!arg.StartsWith(prefix)) continue;
            if (!DateOnly.TryParseExact(arg[prefix.Length..],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,out var date) || date.DayNumber==0) return false;
            GameState.SmokeDay = date.DayNumber;
        }
        int today = GameState.Today;
        GD.Print($"Daily sprint: {DateOnly.FromDayNumber(today):yyyy-MM-dd} / {MissionRoute.Preview(GameState.DailySite(today))}");
        var days = Enumerable.Range(today,MineralWheel.Order.Count).ToArray();
        var courses = days.Select(GameState.DailySite).ToArray();
        return courses.Select(d => d.PrimaryMineral).ToHashSet().SetEquals(MineralWheel.Order) &&
            courses.Select(d => MissionRoute.Preview(d)).Distinct().Count()==courses.Length &&
            courses.Zip(days).All(pair => MineralWheel.Distance(pair.First.PrimaryMineral,pair.First.SecondaryMineral)==1 &&
                pair.First.Seed==GameState.DailySite(pair.Second).Seed);
    }

    public bool CheckMastery()
    {
        if (!GameState.Smoke) return false;
        var ride = new RideStyle();
        var records = new StyleRecords();
        if (ride.Grade!="D" || records.Available!=1) return false;
        if (RideUnits.GrindProgress(479.99f,480)!="23.9/24 m" || RideUnits.GrindProgress(480,480)!="24/24 m" ||
            MissionRoute.Brief(MissionGoal.RailRush,3,true)!="Grind 64 m in total") return false;
        foreach (var type in new[] { ModuleType.Flip, ModuleType.Grab, ModuleType.Grind })
            for (int i=0;i<TrickModule.Count(type);i++)
            {
                int id = StyleRecords.Id(type,i);
                if (type==ModuleType.Grind)
                {
                    ride.StartRail();
                    if (ride.Grind(299) || ride.FinishRail(id)!=299) return false;
                }
                else
                {
                    ride.Complete(id);
                    ride.Land(false,180,190);
                    ride.Clear();
                }
                ride.Bank(records);
                if (records.Mastered.Contains(id) || !records.Best.ContainsKey(id)) return false;
                if (type==ModuleType.Grind)
                {
                    ride.StartRail();
                    if (ride.Grind(240) || !ride.Grind(60) || ride.Grind(15) || ride.FinishRail(id)!=315) return false;
                }
                else
                {
                    ride.Complete(id);
                    if (!ride.Complete(id).EndsWith("×2")) return false;
                    ride.Land(true,180,190);
                    ride.Clear();
                }
                ride.Bank(records);
                int total = records.Mastered.Count;
                if (!records.Mastered.Contains(id) || records.Best[id]!=(type==ModuleType.Grind ? 315 : 2) ||
                    records.Available!=new[] {0,1,3,6,12,24,48,72}.Count(n=>total>=n)) return false;
            }
        records.Paint = records.Trail = 7;
        var copy = JsonSerializer.Deserialize<StyleRecords>(JsonSerializer.Serialize(records));
        if (copy.Mastered.Count!=72 || !copy.IsValid() || copy.RailPixels!=315 || ride.Grade!="S" ||
            !ride.Distances.EndsWith("15.75 m rail")) return false;
        copy.Mastered.Add(999);
        if (copy.IsValid()) return false;
        var bare = new RideStyle();
        var empty = new StyleRecords();
        bare.Grind(310);
        bare.FinishRail(-1);
        bare.Bank(empty);
        if (empty.Best.Any() || empty.Mastered.Any() || empty.RailPixels!=310) return false;
        var still = new RideStyle();
        int flip = StyleRecords.Id(ModuleType.Flip,0);
        for (int i=0;i<10;i++)
        {
            still.Complete(flip);
            if (still.Land(true,0,0)) return false;
            still.Clear();
        }
        if (still.Score!=305 || still.Grade!="C") return false;
        still.Complete(flip);
        if (still.Land(true,79.99f,300) || still.Score!=305) return false;
        still.Clear();
        still.Complete(flip);
        if (!still.Land(true,80,0) || still.Score!=480) return false;
        still.Clear();
        still.Complete(flip);
        if (still.Land(true,0,0) || still.Score!=655) return false;
        still.Clear();
        still.StartRail();
        still.Grind(300);
        still.FinishRail(-1);
        still.StartRail();
        still.Grind(200);
        still.FinishRail(-1);
        still.Complete(flip);
        still.Complete(StyleRecords.Id(ModuleType.Grab,0));
        still.Hit();
        if (!still.Land(true,180,300) || still.BestPoints!=1081 || !still.BestLine.Contains("Nose grab")) return false;
        var link = new RideStyle();
        link.Complete(flip);
        link.Land(true,120,190,manual:true);
        link.Clear();
        link.Complete(flip);
        link.Land(true,120,190,manual:true);
        // Two single-trick jumps. Only the second earns the 25% link step.
        var linked = new StyleRecords();
        link.Bank(linked);
        if (link.Score!=175+218 || link.BestPoints!=link.Score || !link.BestLine.Contains(" → Manual → ") ||
            linked.Best[flip]!=1 || link.LinkedTricks!=2) return false;
        link.Clear();
        link.BreakManual();
        link.Complete(flip);
        link.Land(false,120,190,manual:true);
        if (link.LinkedTricks!=1 || link.Score!=493) return false;
        link.Clear();
        link.Complete(flip);
        link.Land(false,79,190,manual:true);
        if (link.LinkedTricks!=1 || link.Score!=593) return false;
        var grades = new RideStyle();
        foreach (var (length,grade) in new[] { (200,"C"),(500,"B"),(700,"A"),(1000,"S") })
        {
            grades.Grind(length);
            grades.FinishRail(-1);
            if (grades.Grade!=grade) return false;
        }
        return true;
    }

    public bool CheckTrialCompatibility(GameState state)
    {
        if (!GameState.Smoke || state.Data.Daily is not { MineralRails:true, NewCrossings:true, ExpandedRoute:true } best) return false;
        // Retain both generations of sticky-only trials (three and eight layouts).
        best.MineralRails = false;
        try
        {
            foreach (bool eight in new[] { false,true })
            {
                best.NewCrossings = eight;
                if (!state.StartTrial() || state.ActiveMission.Route is not { Expanded:true, MineralRails:false } route ||
                    route.NewCrossings!=eight) return false;
                state.EndPractice();
            }
        }
        finally
        {
            if (state.ActiveMission!=null) state.EndPractice();
            best.NewCrossings = true;
            best.MineralRails = true;
        }
        if (!state.StartTrial()) return false;
        try
        {
            var race = state.ActiveMission.Race;
            if (!state.ActiveMission.Route.MineralRails || race.Previous.Count!=best.Ticks+1) return false;
            var wrongCourse = new GhostRace { Path = race.Path, Seed = race.Seed+1 };
            wrongCourse.Load(best);
            if (wrongCourse.Previous.Count!=0) return false;
            // Same recording ID, different clock. A 60 Hz finish that's just
            // slower than a 120 Hz PB must not be reported as a tie.
            race.PersonalBest = new TrialRecord { TickRate = 2*Engine.PhysicsTicksPerSecond, Ticks = 119, Recording = best.Recording };
            var wrongClock = new GhostRace { Path = race.Path, Seed = race.Seed };
            wrongClock.Load(race.PersonalBest);
            if (wrongClock.Previous.Count!=0 || state.FinishTrial(race,60)!="Finished") return false;
            race.PersonalBest.Ticks++;
            return state.FinishTrial(race,60)=="Matched best" && state.Data.Daily==best;
        }
        finally { state.EndPractice(); }
    }

    public bool Revisit(GameState state) => GameState.Smoke && state.PrepareMission(state.Data.Discoveries[0].Id);

    public void StageDrop(World world,bool loose)
    {
        if (!GameState.Smoke) return;
        var run = GetNode<GameState>("/root/GameState").ActiveMission;
        var view = world.GetViewport().GetCamera3D().GetParent<MissionView3D>();
        if (loose)
        {
            var part = SubmoduleCatalog.Roll(ModuleRarity.Unique,MineralType.Umbra,SubmoduleRole.Offense,new Random(731),false);
            run.Parts.Add(part);
            view.RevealPart(part);
        }
        else
        {
            var visor = RiderGear.Roll(ModuleType.Visor,MineralType.Azure,ModuleRarity.Legendary,10,new Random(731),false);
            run.Cargo.Add(visor);
            view.RevealGear(visor,world.Player.Position+new Vector2(85,-27));
        }
    }
}
