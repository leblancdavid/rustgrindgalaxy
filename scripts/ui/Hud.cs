using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class Hud : CanvasLayer
{
    private ModuleBar _bar = null!;
    private Label _notice = null!;
    private readonly Label _style = new() { Name = "Style", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Label _edge = new() { Name = "Edge", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Control _momentum = new() { Name = "Momentum",
        Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Control _score = new() { Name = "StyleScore",
        Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    private int _points = -1;

    private void DrawScore()
    {
        var style = GetParent<World>().CurrentStyle;
        var tint = style.Score == 0 ? GameUi.Muted : style.Grade is "A" or "S" ? GameUi.Amber : GameUi.Cyan;
        _score.DrawLine(new(0,16),new(0,72),new("627e9c95"));
        _score.DrawString(GameUi.Italic,new(0,24),"STYLE",HorizontalAlignment.Center,124,12,GameUi.Cream);
        _score.DrawString(GameUi.Italic,new(0,54),style.Score==0 ? "–" : style.Grade,HorizontalAlignment.Center,124,32,tint);
        _score.DrawString(GameUi.Display,new(0,75),$"{style.Score:N0} pts",HorizontalAlignment.Center,124,14,GameUi.Paper);
    }

    private void DrawMomentum()
    {
        var rider = GetParent<World>().Player;
        float fill = rider.MomentumFraction;
        var color = fill >= 1 ? GameUi.Amber : fill > 0 ? GameUi.Mint : GameUi.Muted;
        var hub = new Vector2(62,53);
        const float start = Mathf.Pi*1.04f, sweep = Mathf.Pi*.92f;
        _momentum.DrawArc(hub,45,start,sweep+start,48,GameUi.Ink,9,true);
        for (int i=0;i<20;i++)
        {
            float a = start+sweep*i/20;
            var level = Mathf.Clamp(fill*20-i,0,1);
            var tick = new Color("40536e").Lerp(color,level);
            _momentum.DrawArc(hub,45,a,a+sweep*.038f,4,tick,5,true);
        }
        _momentum.DrawString(GameUi.Italic,new(0,45),$"+{rider.MomentumBonus:0%}",HorizontalAlignment.Center,124,23,color);
        _momentum.DrawString(GameUi.Italic,new(0,59),"MOMENTUM",HorizontalAlignment.Center,124,11,GameUi.Cream);
        string state = rider.IsWallRiding ? "WALL RIDE" : rider.IsManual ? "MANUAL" :
            rider.StyleEnabled ? $"{_controls.StyleHint}  ON" : $"{rider.Momentum:0} / {rider.MaxMomentum:0}";
        _momentum.DrawString(GameUi.Italic,new(0,76),state,HorizontalAlignment.Center,124,12,
            rider.StyleEnabled ? GameUi.Cyan : GameUi.Paper);
    }
    internal const float StyleTop = 307;
    private float _styleAge;
    private bool _railAward, _airFlip;
    private string _grade = "", _award = "", _rotation = "";
    private Color _gradeColor;
    private int _links;

    internal void Landing(PlayerController rider, string detail = "", string award = "", int links = 0)
    {
        // A fall needs an immediate correction, even just after a transfer.
        if (rider.Landing==PlayerController.LandingQuality.Fall) _railAward = false;
        if (_railAward && _styleAge<.82f) return;
        var color = rider.Landing switch {
            PlayerController.LandingQuality.Perfect => GameUi.Amber,
            PlayerController.LandingQuality.Good => GameUi.Mint,
            PlayerController.LandingQuality.OK => GameUi.Paper,
            PlayerController.LandingQuality.None => GameUi.Cyan,
            _ => GameUi.Warning
        };
        string grade = rider.Landing switch {
            PlayerController.LandingQuality.None => "COMBO",
            // The tip already gives the angle or explains an unfinished trick.
            PlayerController.LandingQuality.Fall when detail.Length>0 || rider.LandingErrorDegrees<.5f => "FALL",
            _ => $"{rider.LastLandingGrade.ToUpperInvariant()}  {rider.LandingErrorDegrees:0}°"
        };
        if (rider.AirFlips>0 && _rotation.Length>0 && rider.Landing!=PlayerController.LandingQuality.Fall)
            detail = (_rotation+"\n"+detail).TrimEnd();
        _airFlip = false;
        if (detail.Length == 0)
        {
            Style(grade,color);
            return;
        }
        Style(detail,color);
        _style.AddThemeColorOverride("font_color",GameUi.Cream);
        _grade = grade;
        _award = award;
        _links = Mathf.Min(links,5);
        _gradeColor = color;
        _style.AccessibilityName = award.Length>0 ? $"{grade}  {award}\n{detail}" : $"{grade}\n{detail}";
        var plate = Readout();
        plate.ContentMarginTop = 29;
        plate.ContentMarginBottom = 7;
        _style.AddThemeStyleboxOverride("normal",plate);
        float width = GameUi.Italic.GetStringSize(grade+"    "+award,fontSize:17).X;
        _style.CustomMinimumSize = new(Mathf.Max(178,width+36),0);
        _style.ResetSize();
    }

    private void DrawLanding()
    {
        if (_grade.Length==0) return;
        float width = _style.Size.X;
        _style.DrawString(GameUi.Italic,new(17,21),_grade,fontSize:17,modulate:_gradeColor);
        _style.DrawString(GameUi.Italic,new(0,21),_award,HorizontalAlignment.Right,width-11,17,GameUi.Cream);
        if (_links==0) return;
        float step = (width-23)/_links;
        for (int i=0;i<_links;i++)
        {
            float fill = _controls.ReducedMotion ? 1 : Mathf.SmoothStep(0,.15f,_styleAge-.048f*i);
            if (fill>0) GameUi.Slab(_style,new(10+i*step,_style.Size.Y-3,(step-3)*fill,3),
                _links>=4 ? GameUi.Amber : _links>1 ? GameUi.Mint : _gradeColor,2);
        }
    }
    internal void RailAward(string text)
    {
        if (_railAward && _styleAge<.38f) text = _style.Text+"\n"+text;
        _railAward = false;
        Style(text,GameUi.Amber);
        _railAward = true;
    }
    internal void Style(string text,Color accent,bool airFlip = false)
    {
        if (_railAward && _styleAge<.82f) return;
        _grade = "";
        _style.CustomMinimumSize = Vector2.Zero;
        if (airFlip) _rotation = text;
        // A timed finisher can follow the rotation by only a few frames.
        if (!airFlip && _airFlip && _styleAge<.38f) text = _rotation+"\n"+text;
        _airFlip = airFlip;
        _railAward = false;
        _style.Text = text;
        _style.AccessibilityName = text;
        _style.AddThemeColorOverride("font_color",accent);
        _style.AddThemeStyleboxOverride("normal",Readout());
        _style.Modulate = Colors.White;
        _style.ResetSize();
        _styleAge = 0;
        _style.Show();
    }
    internal void Edge(string text)
    {
        if (_edge.Text==text) return;
        _edge.Text = text;
        _edge.Visible = text.Length>0;
    }
    private float _remaining;
    private bool _gateAnnounced, _inArena;
    private readonly HBoxContainer _cargo = new() { Name = "Cargo", MouseFilter = Control.MouseFilterEnum.Ignore };
    private int _lastSegment = -1, _previewed = -1;
    private int _lastRaw = -1, _lastScrap = -1;
    private int _relayBonus;
    private float _relayTime;
    private float? _wreckX;
    private string _destroyed;
    private readonly Label _effects = new() { Name = "ActiveEffects", MouseFilter = Control.MouseFilterEnum.Ignore, Position = new(16,51) };
    internal float CastCaptionTop => _effects.Position.Y + (_effects.Text.Length == 0 ? 0 : _effects.GetMinimumSize().Y + 3);
    private (string Trick, string Ultimate, bool Shield) _effectSources;
    private int _powerHundredths;
    internal bool ShowsChannel(string id,bool ultimate) =>
        id == (ultimate ? _effectSources.Ultimate : _effectSources.Trick);

    // Read the controls once per draw, even when a dozen hits compete for space.
    internal void ReserveReadouts(List<Rect2> reserved)
    {
        if (_style.Visible) reserved.Add(_style.GetGlobalRect());
        if (_edge.Visible) reserved.Add(_edge.GetGlobalRect());
        if (_notice.Visible) reserved.Add(_notice.GetGlobalRect());
        if (_guide is { Visible:true }) reserved.Add(_guide.GetGlobalRect());
        if (_effects.Text.Length>0) reserved.Add(_effects.GetGlobalRect());
        if (_practiceTricks is { Visible:true }) reserved.Add(_practiceTricks.GetGlobalRect());
        reserved.Add(_objective.GetGlobalRect());
    }

    private double _effectsIn;
    private Label _guide;
    private Label _practiceTricks;
    private GameSettings _controls;
    private bool _landed, _opening;
    private int _jumpStep = -1;
    private RideWall _caught;
    private readonly Label _objective = new() { Name = "Objective", HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Control _event = new() { Name = "RouteEvent", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    private int _segments;
    private Color _regionTint;
    private string _route = "";

    private static StyleBoxEmpty Readout()
    {
        var panel = new StyleBoxEmpty();
        panel.SetContentMarginAll(8);
        panel.ContentMarginLeft = panel.ContentMarginRight = 13;
        return panel;
    }

    private static void Lettering(Label label)
    {
        label.AddThemeConstantOverride("outline_size",3);
        label.AddThemeColorOverride("font_outline_color",new Color("071020dc"));
    }

    // Feather out into play space on both sides of a caption. The combo
    // stays anchored to the left edge as the rider adds tricks to the line.
    internal static void Caption(Label label,bool left=false)
    {
        Lettering(label);
        var backing = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, ShowBehindParent = true };
        label.AddChild(backing);
        backing.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        backing.Draw += () => GameUi.CaptionShade(backing,new Rect2(Vector2.Zero,backing.Size)
            .GrowSide(Side.Left,left ? 15 : 0));
    }

    private void DrawProgress()
    {
        if (_segments == 0) return;
        _objective.DrawString(GameUi.Italic,new(16,17),_route,HorizontalAlignment.Left,-1,13,_regionTint.Lightened(.32f));
        float start = 25+GameUi.Italic.GetStringSize(_route,fontSize:13).X;
        float width = _objective.Size.X-start-10;
        if (width <= 0) return;
        if (width < _segments*4)
        {
            // Keep the position legible when individual segments would be a pixel wide.
            float x = width*_lastSegment/_segments;
            _objective.DrawRect(new(start,9,width,6),new Color("34425f"));
            if (x>0) _objective.DrawRect(new(start,9,x,6),GameUi.Cyan);
            _objective.DrawRect(new(start+x,9,Mathf.Max(3,width/_segments),6),GameUi.Amber);
        }
        else GameUi.Meter(_objective,new(start,9,width,6),_segments,_lastSegment,GameUi.Cyan,true);
        if (_wreckX is float wreck)
        {
            float x = start+width*Mathf.Clamp(wreck/(_segments*MissionRoute.Width),0,1);
            foreach (int side in new[]{-1,1})
            {
                Vector2 a = new(x-4,12-side*5), b = new(x+4,12+side*5);
                _objective.DrawLine(a,b,GameUi.Ink,5,true);
                _objective.DrawLine(a,b,GameUi.Warning,2,true);
            }
        }
    }

    internal void MarkWreck(float x,string cause)
    {
        _wreckX = x;
        _objective.AccessibilityDescription = $"Last wreck: segment {GetParent<World>().SegmentIndex+1}";
        _objective.QueueRedraw();
        _destroyed = cause.Length == 0 ? "Destroyed" : $"Destroyed by {cause}";
    }

    private void DrawEvent()
    {
        var ride = GetParent<World>().Events;
        if (ride.Active == RideEvent.None) return;
        var color = ride.Locked ? GameUi.Warning : ride.Active==RideEvent.Signal ? GameUi.Amber : GameUi.Cyan;
        var (title,goal) = ride.Prompt;
        _event.DrawString(GameUi.Italic,new(20,19),title,HorizontalAlignment.Left,-1,16,color);
        string extra = ride.Clock;
        if (extra.Length == 0) extra = $"+{ride.Reward} scrap";
        _event.DrawString(GameUi.Italic,new(18,19),extra,HorizontalAlignment.Right,247,15,GameUi.Amber);
        _event.DrawString(GameUi.Body,new(18,39),goal,HorizontalAlignment.Left,-1,16,GameUi.Paper);
        _event.DrawString(GameUi.Italic,new(18,39),ride.Count,HorizontalAlignment.Right,247,15,GameUi.Cream);
        int steps = ride.Target <= 4 ? ride.Target : 12;
        GameUi.Meter(_event,new(17,46,249,6),steps,steps*(float)ride.Progress/ride.Target,color);
    }

    internal void RelayPayout(int scrap)
    {
        _relayBonus = scrap;
        _relayTime = 2;
        _lastScrap = -1;
    }

    private void Cargo(World world)
    {
        foreach (Node child in _cargo.GetChildren()) { _cargo.RemoveChild(child); child.QueueFree(); }
        void Count(string icon, string text, Color color)
        {
            var cell = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeFontOverride("font",GameUi.Italic);
            cell.AddThemeFontSizeOverride("font_size",14);
            cell.AddThemeColorOverride("font_color",color);
            Lettering(cell);
            var box = Readout();
            box.ContentMarginLeft = 33;
            box.ContentMarginRight = 4;
            cell.AddThemeStyleboxOverride("normal",box);
            cell.Draw += () => EquipmentArt.Symbol(cell,icon,new(18,cell.Size.Y/2),23);
            _cargo.AddChild(cell);
        }
        string relay = _relayTime>0 ? $"   /   Relay +{_relayBonus}" : "";
        Count("Scrap",$"{_lastScrap} scrap{relay}",GameUi.Amber);
        if (_inArena || _relayTime>0 || _lastRaw == 0 || world.CollectedMinerals.Count(m => m.Value > 0) > 3)
            Count("Minerals",$"{_lastRaw} minerals",GameUi.Cyan);
        else foreach (var (type,amount) in world.CollectedMinerals)
            if (amount > 0) Count(type.ToString(),$"{amount} {type}",EquipmentArt.Mineral(type));
        _cargo.ResetSize();
    }

    public override void _Ready()
    {
        _bar = GetNode<ModuleBar>("ModuleBar");
        _notice = GetNode<Label>("Notice");
        var state = GetNode<GameState>("/root/GameState");
        _controls = state.Settings;
        _notice.AddThemeFontOverride("font",GameUi.Italic);
        _notice.AddThemeFontSizeOverride("font_size",17);
        _notice.AddThemeColorOverride("font_color",GameUi.Cream);
        _notice.AddThemeStyleboxOverride("normal",Readout());
        Caption(_notice);
        AddChild(_cargo);
        _cargo.Visible = state.ActiveMission?.Practice != true;
        if (state.ActiveMission?.TrainingDeck == true)
        {
            _practiceTricks = new Label { Name = "PracticeTricks", Position = new(14,12),
                MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            _practiceTricks.AddThemeFontOverride("font",GameUi.Body);
            _practiceTricks.AddThemeFontSizeOverride("font_size",15);
            _practiceTricks.AddThemeColorOverride("font_color",GameUi.Paper);
            Lettering(_practiceTricks);
            var panel = Readout();
            panel.ContentMarginTop = panel.ContentMarginBottom = 4;
            _practiceTricks.AddThemeStyleboxOverride("normal",panel);
            AddChild(_practiceTricks);
        }
        _cargo.Position = new(14,12);
        _cargo.AddThemeConstantOverride("separation",6);
        AddChild(_objective);
        _objective.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _objective.OffsetLeft = -346;
        _objective.OffsetRight = -14;
        _objective.OffsetTop = 12;
        _objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _objective.AddThemeFontOverride("font",GameUi.Body);
        _objective.AddThemeFontSizeOverride("font_size", 16);
        Lettering(_objective);
        var plate = Readout();
        plate.ContentMarginTop = 20;
        _objective.AddThemeStyleboxOverride("normal",plate);
        _objective.Draw += DrawProgress;
        AddChild(_event);
        _event.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        _event.OffsetLeft = -144;
        _event.OffsetRight = 144;
        _event.OffsetTop = 12;
        _event.OffsetBottom = 71;
        _event.Draw += DrawEvent;
        AddChild(_effects);
        _effects.VerticalAlignment = VerticalAlignment.Top;
        _effects.AddThemeColorOverride("font_color",new("a8ffea"));
        _effects.AddThemeFontOverride("font",GameUi.Body);
        _effects.AddThemeFontSizeOverride("font_size",14);
        _effects.AddThemeStyleboxOverride("normal",new StyleBoxEmpty { ContentMarginLeft = 11 });
        Lettering(_effects);
        _effects.Draw += () =>
        {
            if (_effects.Text.Length>0)
                _effects.DrawLine(new(2,3),new(2,_effects.Size.Y-2),GameUi.Mint,3);
        };
        foreach (var label in new[]{_style,_edge})
        {
            AddChild(label);
            label.AddThemeFontOverride("font",GameUi.Italic);
            label.AddThemeFontSizeOverride("font_size",15);
            label.AddThemeColorOverride("font_color",label==_style ? GameUi.Cream : GameUi.Amber);
        }
        _edge.AddThemeStyleboxOverride("normal",Readout());
        Lettering(_edge);
        Caption(_style,true);
        _style.Draw += DrawLanding;
        _edge.Position = new(810,300);
        AddChild(_momentum);
        _momentum.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _momentum.OffsetLeft = -474;
        _momentum.OffsetRight = -350;
        _momentum.OffsetTop = -90;
        _momentum.OffsetBottom = -7;
        _momentum.Draw += DrawMomentum;
        AddChild(_score);
        _score.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _score.OffsetLeft = 350;
        _score.OffsetRight = 474;
        _score.OffsetTop = -90;
        _score.OffsetBottom = -7;
        _score.Draw += DrawScore;
    }

    internal void StartGuide(bool opening)
    {
        _opening = opening;
        _guide = new Label
        {
            Name = "RideGuide", HorizontalAlignment = HorizontalAlignment.Center, Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(_guide);
        _guide.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _guide.OffsetLeft = -322;
        _guide.OffsetRight = 322;
        _guide.OffsetTop = -135;
        _guide.OffsetBottom = -101;
        _guide.AddThemeFontOverride("font",GameUi.Body);
        _guide.AddThemeFontSizeOverride("font_size", 15);
        _guide.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _guide.GrowVertical = Control.GrowDirection.Begin;
        _guide.AddThemeColorOverride("font_color", GameUi.Paper);
        Caption(_guide);
        var panel = Readout();
        panel.ContentMarginTop = panel.ContentMarginBottom = 6;
        panel.ContentMarginLeft = panel.ContentMarginRight = 43;
        _guide.AddThemeStyleboxOverride("normal",panel);
        _guide.Draw += DrawGuide;
        _guide.VisibilityChanged += PlaceNotice;
        _guide.Resized += PlaceNotice;
        PlaceNotice();
        var world = GetParent<World>();
        if (world.InMine) StartMineGuide(world.Player);
        else if (opening) world.Player.LandedTricks += _ => _landed = true;
        else world.Player.WallCaught += () => _caught = world.ActiveLevel.TileGenerator.ActiveTiles[world.SegmentIndex].Wall;
    }

    private const string StepSeparator = "   →   ";
    private void DrawGuide()
    {
        GameUi.Stripes(_guide,new(_guide.Size.X-39,_guide.Size.Y/2+6),3,GameUi.Cyan);
        if (_jumpStep < 0 || _guide.GetLineCount()!=2) return;
        var line = _guide.Text.Split('\n')[1];
        float Width(string text) => GameUi.Body.GetStringSize(text,fontSize:15).X;
        float x = (_guide.Size.X-Width(line))*.5f;
        int i = 0;
        foreach (var step in line.Split(StepSeparator))
        {
            float w = Width(step);
            _guide.DrawRect(new(x,_guide.Size.Y-5,w,2),
                i==_jumpStep ? GameUi.Amber : i<_jumpStep ? GameUi.Mint : new Color("52637c"));
            x += w+Width(StepSeparator);
            i++;
        }
    }

    private void PlaceNotice()
    {
        // GrowDirection.Begin moves the rendered top as lines wrap; the
        // requested top offset is still the height of a single-line guide.
        float bottom = _guide is { Visible:true } ? _guide.OffsetBottom-_guide.Size.Y-5 : -101;
        _notice.OffsetTop = bottom-40;
        _notice.OffsetBottom = bottom;
    }

    private string Lesson(World world, PlayerController player)
    {
        string Key(int index) => $"[{_controls.NameOf(index)}]";
        int segment = world.SegmentIndex;
        if (world.IsMissionComplete() || world.TimedOut || player.IsDead) return "";
        if (!world.InMine && !_opening) return RouteGuide(world,player);
        if (!world.InMine && !world.RodeSurface) return "";
        if (player.IsRecovering) return "Finish your trick and level the board before landing.";
        if (world.InMine) return MineLesson(world,player);
        string flip = EquipmentArt.KickflipKey(player.Loadout);
        if (world.Events.Locked)
        {
            if (_notice.Visible) return "";
            if (flip != "") return $"Clear the wave to drop the dome. Jump and tap [{flip}] to fire Ice Lance.";
            return player.Loadout.HasRangedAirTrick ? "Use your air attack to clear the wave and drop the dome." : _controls.EquipKickflipHint;
        }
        if (player.IsGrinding) return $"Balance with {Key(0)} / {Key(1)}. " +
            (world.FirstRailBoost ? $"Charge {Key(2)} to jump off." : $"Grind {RideUnits.Distance(RideStyle.LongGrind)} for a boost.");
        if (player.IsManual) return $"Balance with {Key(0)} / {Key(1)}. Ollie to link tricks. " +
            $"{(_controls.ToggleStyle ? "Tap" : "Release")} [{_controls.StyleHint}] to stop.";
        if (segment >= 10) return $"Ride {Key(1)} through the green gate to keep your cargo.";
        if (segment == 5 || segment == 4 && player.Position.X > 4.65f * MissionRoute.Width)
            return $"Gap ahead: release a charged {Key(2)} near the edge or hold {Key(3)} for the rail.";
        if (segment == 2 || segment == 1 && player.Position.X > 1.6f * MissionRoute.Width)
            return $"Jump toward the glowing edge. Hold {Key(3)} as you descend to grind" +
                (player.Loadout.Grind?.InstanceId == "starter-Grind" ? " and gain a shield." : ".");
        if (flip == "" && !player.Loadout.HasRangedAirTrick) return _controls.EquipKickflipHint;
        if (segment < 2 || !_landed && segment < 5)
        {
            string ride = $"Ride {Key(1)} for crystals. Release direction at takeoff to coast.";
            if (flip == "") return $"{ride}\nHold {Key(2)} to charge. Release to jump and land level.";
            _jumpStep = player.RepeatSlot>=0 ? 3 : !player.IsOnFloor() ? 2 : player.JumpCharge>=.98f ? 1 : 0;
            return $"{ride}\nHold {Key(2)} to charge{StepSeparator}Release{StepSeparator}Tap [{flip}] for Ice Lance{StepSeparator}Land level";
        }
        if (segment == 3) return "Collect crystals as you ride. Extraction banks your cargo.";
        if (segment == 6) return "A fall returns you to a beacon. Destruction costs half your carried resources.";
        if (segment == 7) return $"{_controls.StylePrompt} to manual. Ollie to link. " +
            (_controls.ToggleStyle ? "Tap again for another manual." : "Release and hold again for another manual.");
        if (segment == 8) return "Dodge a shot just after takeoff. A close miss gives you a burst of speed.";
        return "";
    }

    public void Notify(string text, float duration = 2f)
    {
        if (_notice.Text != text)
        {
            float width = Mathf.Min(800,GameUi.Italic.GetStringSize(text,fontSize:17).X+50);
            _notice.OffsetLeft = -width/2;
            _notice.OffsetRight = width/2;
            _notice.Text = text;
            PlaceNotice();
        }
        _notice.Visible = true;
        _notice.Modulate = Colors.White;
        _remaining = duration;
    }

    public override void _Process(double delta)
    {
        _effectsIn -= delta;
        if (_relayTime>0 && (_relayTime-=(float)delta)<=0) _lastScrap = -1;
        if (_style.Visible)
        {
            _styleAge += (float)delta;
            if (_grade.Length>0 && !_controls.ReducedMotion && _styleAge<.4f) _style.QueueRedraw();
            float y = StyleTop+(_controls.ReducedMotion ? 0 : 11*(1-Mathf.SmoothStep(0,.16f,_styleAge)));
            // A wrapped route notice and a tutorial can share the bottom edge.
            // Keep the entire trick receipt above them when their widths overlap.
            if (_notice.Visible && 15+_style.Size.X+8>_notice.Position.X)
                y = Mathf.Min(y,_notice.Position.Y-_style.Size.Y-5);
            _style.Position = new(15,y);
            _style.Modulate = new Color(Colors.White,1-Mathf.SmoothStep(.9f,1.3f,_styleAge));
            if (_styleAge>=1.3f) _style.Hide();
        }
        if (_remaining <= 0) return;
        _remaining -= (float)delta;
        _notice.Visible = _remaining > 0;
        if (_remaining<.18f) _notice.Modulate = new Color(Colors.White,Mathf.SmoothStep(0,.18f,_remaining));
    }

    public void ShowRespawnMessage()
    {
        var world = GetParent<World>();
        var hint = CrossingCue(world.ActiveLevel.TileGenerator.ActiveTiles[world.SegmentIndex]);
        Notify(hint.Length > 0 ? hint : "Respawned", 2.6f);
    }

    private string CrossingCue(LevelTile tile)
    {
        if (!tile.IsRailCourse)
            return _opening && _controls.Hints && tile.CrossingHint==TraversalTile.Crossings[0].Hint
                ? "" : tile.CrossingHint;
        if (!_controls.Hints) return tile.Course.Name;
        var grind = _controls.NameOf(3);
        var jump = _controls.NameOf(2);
        return tile.CourseVariant switch
        {
            RailCourse.Split => $"Hold [{grind}]   •   Release [{jump}] on gold at {RailCourse.HighCharge:0%}+ for High Road",
            RailCourse.Breakaway => $"Rail collapsing   •   Hold [{grind}] and release [{jump}] on gold",
            _ => $"Hold [{grind}]   •   Charge [{jump}] and release on gold"
        };
    }

    // Keep choices and wall instructions independent of the timed radio.
    // An event can end only a few frames before the next tile starts.
    private string RouteGuide(World world,PlayerController player)
    {
        var level = world.ActiveLevel;
        var tiles = level.TileGenerator.ActiveTiles;
        if (!world.SoloTrial && world.Events.Active==RideEvent.None)
        {
            for (int i=world.SegmentIndex;i<tiles.Count && i<=world.SegmentIndex+1;i++)
            {
                var tile = tiles[i];
                float x = player.Position.X-tile.Position.X;
                if (x < -420) break;
                if (tile == level.Fork && level.UpperCache is { } upper && level.LowerCache is { } lower &&
                    player.Position.X <= upper.Position.X)
                    return $"Choose one cache   /   ↑ Rail: {upper.Amount} {upper.Mineral} + {TileLevelIndustrial.HighLineScrap} scrap" +
                        $"   ·   ↓ Deck: {lower.Amount} {lower.Mineral}";
                if (tile.Wall is { } wall && x<=RideWall.Right)
                {
                    if (x<0) _caught = null;
                    if (wall!=_caught && !player.IsWallRiding)
                        return player.StyleEnabled ? "Wall ride ready   /   Jump toward the violet arrows" :
                            $"Wall ride   /   Jump toward the violet arrows. {_controls.StylePrompt} in the air.";
                }
            }
        }
        if (_practiceTricks is { Visible:true } || _practiceTricks!=null && player.RepeatSlot>=0)
            return "Next shows repeat power (minimum 25%). Land or switch tricks for full power.";
        return "";
    }

    private void PreviewChallenge(World world)
    {
        // Give riders leaving a fast descent time to charge before the first jump.
        int next = _lastSegment + 1;
        if (!_controls.Hints || world.InMine || next >= _segments || next == _previewed || _remaining > 0) return;
        var tile = world.ActiveLevel.TileGenerator.ActiveTiles[next];
        if (tile.Position.X-world.Player.Position.X > 420) return;
        if (tile.IsRailCourse)
        {
            _previewed = next;
            Notify($"{tile.Course.Name} ahead   /   Hold [{_controls.NameOf(3)}] to catch the rail");
            return;
        }
        if (world.SoloTrial || !world.Events.Pending(next)) return;
        _previewed = next;
        string hint = tile.Event switch
        {
            RideEvent.Signal => world.Events.SignalHint,
            RideEvent.Parkour when tile.GetChildren().OfType<GrindRail>().Any(r=>r.IsSticky) =>
                $"Parkour ahead   •   Hold [{_controls.NameOf(3)}] to catch black rails between rings",
            RideEvent.Parkour => $"Parkour ahead   •   Charge [{_controls.NameOf(2)}] for the rings",
            RideEvent.Grind => $"Grind line ahead   •   Jump and hold [{_controls.NameOf(3)}] to catch the rail",
            RideEvent.Freestyle => "Freestyle ahead   •   Use the launch pad for tricks",
            RideEvent.Damage => "Damage rush ahead   •   Attack the armored pair",
            _ => ""
        };
        if (hint.Length > 0) Notify(hint);
    }

    public void UpdatePlayerState(PlayerController player)
    {
        _bar.UpdateState(player);
        var world = GetParentOrNull<World>();
        if (world != null)
        {
            if (player.IsDead || world.IsMissionComplete() || world.TimedOut) { Edge(""); _style.Hide(); }
            _momentum.Visible = !player.IsDead && !world.IsMissionComplete() && !world.TimedOut;
            if (_momentum.Visible) _momentum.QueueRedraw();
            _score.Visible = _momentum.Visible;
            if (_points!=world.CurrentStyle.Score)
            {
                _points = world.CurrentStyle.Score;
                _score.AccessibilityName = _points==0 ? "Style: 0 points" : $"Style {world.CurrentStyle.Grade}: {_points} points";
                _score.QueueRedraw();
            }
            bool eventActive = world.Events.Active != RideEvent.None;
            if (eventActive && !_event.Visible)
            {
                // Retire the approach warning before it can cover the rider in the arena.
                _remaining = 0;
                _notice.Hide();
            }
            _event.Visible = eventActive;
            if (eventActive) _event.QueueRedraw();
            if (_wreckX is float wreck && !player.IsDead && player.Position.X > wreck)
            {
                _wreckX = null;
                _objective.AccessibilityDescription = "";
                _objective.QueueRedraw();
            }
            if (_guide != null)
            {
                int previous = _jumpStep;
                _jumpStep = -1;
                _guide.Text = Lesson(world,player);
                _guide.Visible = _controls.Hints && _guide.Text.Length > 0;
                if (previous!=_jumpStep) _guide.QueueRedraw();
            }
            var boss = world.ActiveLevel.Boss;
            bool arena = eventActive || IsInstanceValid(boss) && boss.ShowArena;
            int raw = world.GetTotalCollectedMinerals();
            if (raw != _lastRaw || world.ScrapCollected != _lastScrap || arena != _inArena)
            {
                // Reserve the center for guardian health or a route event.
                _inArena = arena;
                _objective.OffsetLeft = arena ? -318 : -346;
                _lastRaw = raw;
                _lastScrap = world.ScrapCollected;
                if (_cargo.Visible) Cargo(world);
                _route = world.RouteText();
                _objective.QueueRedraw();
            }
            if (_practiceTricks != null && _practiceTricks.Text != player.PracticeResult)
            {
                _practiceTricks.Text = player.PracticeResult;
                _practiceTricks.Visible = player.PracticeResult.Length > 0;
                _practiceTricks.ResetSize();
                _effects.Position = new(16,Mathf.Max(51,_practiceTricks.Size.Y+18));
            }
            // Show the current output as the slot builds power. Avoid rebuilding
            // the label for sub-hundredth changes during a long grind.
            var sources = player.EffectSources;
            int power = sources.Trick == null ? 0 : Mathf.RoundToInt(player.ChannelPower*100);
            if (_effectsIn<=0 || _effectSources != sources || _powerHundredths != power)
            {
                _effectSources = sources;
                _powerHundredths = power;
                _effectsIn = .1;
                _effects.Text = string.Join("\n",player.CurrentEffects(compact:true).Take(3));
                _effects.ResetSize();
            }
            string status = eventActive ? "" : world.EventStatus();
            string objective = world.IsMissionComplete() ? "" : world.HudObjective() + (status.Length == 0 ? "" : "\n" + status);
            if (_objective.Text != objective)
            {
                _objective.Text = objective;
                _objective.OffsetBottom = _objective.OffsetTop; // Grow or shrink with timed events.
            }
            if (_lastSegment != world.SegmentIndex)
            {
                _lastSegment = world.SegmentIndex;
                _route = world.RouteText();
                var tile = world.ActiveLevel.TileGenerator.ActiveTiles[_lastSegment];
                _segments = world.ActiveLevel.TileGenerator.ActiveTiles.Count;
                _regionTint = new Color(MissionRoute.Regions[(int)tile.Zone].Accent);
                _objective.QueueRedraw();
                var hint = CrossingCue(tile);
                if (tile is PassageTile { Kind:Passage.ZeroG })
                    hint = _controls.Hints ? $"Gravity offline   /   {_controls.ThrustHint} to thrust   ·   Release to drift" :
                        "Gravity offline   /   Boosters online";
                if (!world.SoloTrial && tile.Event == RideEvent.Lockdown && world.Events.Pending(_lastSegment))
                    hint = "Force field ahead   •   Prepare to fight";
                if (world.InMine) MineTransmission(world);
                else if (tile.Transition && world.EnterRegion() is { Length:>0 } story) hint = story;
                if (hint.Length > 0) Notify(hint, hint.Length > 60 ? 4f : 2.6f);
            }
            if (!eventActive && !player.IsDead) PreviewChallenge(world);
        }
        if (world?.TimedOut == true)
            Notify($"{world.Objective()}   •   {_controls.AcceptHint} for results");
        else if (world != null && world.IsMissionComplete())
            Notify((player.CurrentHealth is 1 or 2 ? $"Extracted with {player.CurrentHealth} hull" : "Extracted") +
                $"   •   {_controls.AcceptHint} for results");
        else if (player.IsDead)
            Notify($"{_destroyed}   •   Respawning…");
        else if (world != null && !_gateAnnounced && world.CanExtract())
        {
            _gateAnnounced = true;
            if (world.Defeated > 0 || world.GetTotalCollectedMinerals() > 0)
                Notify("Gate unlocked   •   Ride right to extract");
        }
    }
}
