using Godot;
using System.Collections.Generic;
using System.Linq;

// Share the scene's stills across selections, even for a long catalog of sites.
internal partial class OrbitPreview : Control
{
    private readonly Texture2D _sky = GameUi.Nebula;
    private SubViewport _ringed, _cratered;
    private Texture2D _wreck, _station, _belt, _ship;
    private PlaceholderModels _parts;
    private PlaceholderModels Parts => _parts ??= new();
    private readonly Dictionary<Faction,Texture2D> _warships = new();
    private readonly List<Button> _markers = new();
    private DiscoveryRecord _site;
    private GameData _sector;
    private int _count;
    private Color _accent;
    private MineralType? _mining;
    private Texture2D _arrival;
    private float _approach = 1, _scan = 1;
    private Tween _sweep;
    private bool Chart => _markers.Count > 0;
    private bool FrameCraft => Chart && _site?.DestinationType is DestinationType.AbandonedShip
        or DestinationType.RivalShip or DestinationType.AbandonedStation;
    private const float MarkerInset = 56, MarkerHeight = 46;
    private float Radius => Chart ? Mathf.Min(Size.X*.3f,(Size.Y-51)*.5f) : Mathf.Min(Size.X*.22f,Size.Y*.43f);
    private bool Rocky => _site?.DestinationType == DestinationType.BarrenPlanet || _site is { DestinationType: DestinationType.Planet,
        EnvironmentTheme: EnvironmentTheme.Rocky or EnvironmentTheme.Derelict };

    internal static OrbitPreview Create(Color accent, int height, Texture2D ship = null) => new()
    {
        _accent = accent, _ship = ship, CustomMinimumSize = new(0,height), ClipContents = true,
        MouseFilter = MouseFilterEnum.Ignore
    };

    public override void _Ready()
    {
        _ringed = GameUi.PlanetView(this,Colors.White,(int)CustomMinimumSize.Y*4,false);
        if (Chart) Resized += PositionMarkers;
    }

    internal void ShowSector(GameData sector)
    {
        _sector = sector;
        _accent = new(Campaign.OrbitColors[sector.Sector]);
        QueueRedraw();
    }

    // The flight plays inside the scrollable log. Closing the log immediately
    // returns focus to the scanner, even while the ship is still in frame.
    internal void Arrive(GameData data,GameSettings settings)
    {
        ShowSector(data);
        AccessibilityName = $"{Campaign.Title(data)}. {Campaign.Conditions[data.Sector]}";
        var view = GameUi.PortraitView(this,new(820,410));
        view.AddChild(ShipModels.Miner(Parts,false));
        var lens = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal };
        view.AddChild(lens);
        view.AddChild(new DirectionalLight3D { RotationDegrees = new(-47,-32,0), LightColor = new("ffe7cb"),
            LightEnergy = 1.63f, ShadowEnabled = true, DirectionalShadowMaxDistance = 205 });
        var rim = new DirectionalLight3D { LightColor = _accent, LightEnergy = 2.12f };
        view.AddChild(rim);
        _arrival = view.GetTexture();
        void Frame(float t)
        {
            _approach = Mathf.SmoothStep(0,1,t);
            lens.RotationDegrees = new(-8+4*_approach,-19+19*_approach,0);
            lens.Position = lens.Basis.Z*100;
            lens.Size = 32-5*_approach;
            rim.RotationDegrees = new(-18,119+27*_approach,0);
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            QueueRedraw();
        }
        if (settings.ReducedMotion) Frame(1);
        else
        {
            Frame(0);
            CreateTween().TweenMethod(Callable.From<float>(Frame),0f,1f,2.6);
        }
    }

    internal void Survey(GameSettings settings)
    {
        _sweep?.Kill();
        _scan = 1;
        if (settings.ReducedMotion || settings.ReducedFlash) return;
        _sweep = CreateTween();
        _sweep.TweenMethod(Callable.From<float>(value =>
        {
            _scan = value;
            QueueRedraw();
        }),0f,1f,1.15);
    }

    internal void ShowLandings(int count)
    {
        _count = count;
        QueueRedraw();
    }

    internal string SiteType => _site.DestinationType switch
    {
        DestinationType.AbandonedShip => "Abandoned ship",
        DestinationType.AbandonedStation => "Abandoned station",
        DestinationType.Asteroid => "Asteroid field",
        DestinationType.BarrenPlanet => "Barren planet",
        DestinationType.RivalShip => "Rival warship",
        DestinationType.MineralWorld => "Mineral world",
        _ => $"{EnvironmentCatalog.GetDisplayName(_site.EnvironmentTheme)} planet"
    };

    internal void ShowSite(DiscoveryRecord site, bool drill = false)
    {
        bool changed = _site != site;
        if (changed && _sweep!=null) { _sweep.Kill(); _sweep = null; _scan = 1; }
        _site = site;
        var fleet = Faction.Owner(site);
        _mining = drill ? site.SecondaryMineral : _ship != null ? site.PrimaryMineral : null;
        _accent = drill ? EquipmentArt.Mineral(site.SecondaryMineral) :
            site.IsPlanet ? EquipmentArt.Mineral(site.PrimaryMineral) : fleet?.Paint.Accent ?? EquipmentArt.Mineral(site.PrimaryMineral);
        if (Rocky)
            _cratered ??= GameUi.PlanetView(this,Colors.White,(int)CustomMinimumSize.Y*4,true);
        if (changed && site.IsPlanet)
        {
            // Reuse one still per shape, redrawing only on destination changes.
            var view = Rocky ? _cratered : _ringed;
            var surface = (ShaderMaterial)view.GetNode<MeshInstance3D>("Orbit/Planet").MaterialOverride;
            surface.SetShaderParameter("terrain_offset",new Vector2(site.ChartSeed & 255,(site.ChartSeed>>8) & 255)*.13f);
            surface.SetShaderParameter("sunlit",EquipmentArt.Mineral(site.PrimaryMineral));
            surface.SetShaderParameter("coast",site.DestinationType == DestinationType.BarrenPlanet
                ? Colors.Black : EquipmentArt.Mineral(site.SecondaryMineral));
            surface.SetShaderParameter("summit",site.ThirdMineral is { } third ? EquipmentArt.Mineral(third) : Colors.Black);
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
        if (site.DestinationType == DestinationType.AbandonedShip && _wreck == null)
            _wreck = GameUi.MinerPortrait(this,Parts,wreck:true);
        if (site.DestinationType == DestinationType.AbandonedStation && _station == null)
            _station = GameUi.StationPortrait(this,Parts);
        if (site.DestinationType == DestinationType.Asteroid)
            _belt ??= GameUi.Craft(this,PlaceholderModels.BeltPreview(),94);
        if (site.DestinationType == DestinationType.RivalShip && !_warships.ContainsKey(fleet))
            _warships[fleet] = GameUi.WarshipPortrait(this,Parts,fleet);
        PositionMarkers();
        QueueRedraw();
    }

    internal void AddMarker(Button button, int index)
    {
        _markers.Add(button);
        AddChild(button);
        var face = new Control { MouseFilter = MouseFilterEnum.Ignore };
        button.AddChild(face);
        face.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.Draw += face.QueueRedraw;
        face.Draw += () => DrawMarker(face,button,index);
    }

    // The pin and its callout form a single hit target. Keep the middle clear
    // for the late signal, even at the shortest height with travel enabled.
    private void PositionMarkers()
    {
        if (!Chart || _site == null || Size.Y < 200) return;
        for (int i=0;i<_markers.Count;i++)
        {
            var button = _markers[i];
            button.Size = new(134,MarkerHeight);
            var pin = Size*.5f;
            if (i != Campaign.Signal)
            {
                int side = i%2 == 0 ? -1 : 1;
                int bits = _site.ChartSeed >> (i*6);
                float dx = Mathf.Min(Radius*.46f+(bits&7),Size.X*.5f-button.Size.X+14);
                float dy = Mathf.Clamp(Radius*.44f+((bits>>3)&7),48,Size.Y*.5f-54);
                if (FrameCraft)
                {
                    // Keep the engines and prow between the two rows of callouts.
                    dx = Size.X*.5f-button.Size.X+12;
                    dy = Size.Y*.5f-MarkerInset;
                }
                pin += new Vector2(side*dx,i<2 ? -dy : dy);
            }
            button.Position = (pin - PinOffset(i)).Round();
        }
    }

    private static Vector2 PinOffset(int index) => new(index%2==0 && index!=Campaign.Signal ? 115 : 19,23);

    private void DrawMarker(Control face, Button button, int index)
    {
        if (_site == null || index >= _count) return;
        var area = _site.Areas[index];
        var owner = Faction.Owner(_site,index);
        bool focus = button.HasFocus(), selected = button.ButtonPressed, cleared = area.Clears>0;
        var ink = GameUi.Ink;
        var color = owner == null ? GameUi.Cyan : EquipmentArt.Mineral(owner.Mineral);
        var edge = focus ? GameUi.Amber : selected ? GameUi.Cyan : button.Disabled ? GameUi.Muted : color;
        var pin = PinOffset(index);
        bool left = pin.X > 20;
        var fill = focus ? GameUi.Amber : selected ? new Color("124552") :
            button.IsHovered() ? new Color("345372") : new Color("0d1b32");
        float x = left ? 1 : 40;
        face.DrawLine(pin,pin+Vector2.Right*(left ? -32 : 32),ink,5);
        face.DrawLine(pin,pin+Vector2.Right*(left ? -32 : 32),edge,2);
        GameUi.Faceplate(face,new(x,2,93,42),5,fill,focus ? GameUi.Rust : edge);
        face.DrawString(GameUi.Italic,new(x+11,18),index == Campaign.Signal ? "SIGNAL" : $"AREA {index+1:00}",
            fontSize:12,modulate:focus ? ink : edge);
        if (owner != null) EquipmentArt.Symbol(face,owner.Mineral.ToString(),new(x+78,13),16);
        face.DrawString(GameUi.Body,new(x+11,36),button.Disabled ? "Locked" : button.Text,
            fontSize:15,modulate:focus ? ink : button.Disabled ? GameUi.Muted : GameUi.Paper);
        face.DrawCircle(pin,15,ink,true,-1,true);
        if (area.Approach.Length>0 && !cleared && area.Visits>0)
        {
            int stages = area.Approach.Length+1;
            float step = Mathf.Tau/stages;
            face.DrawCircle(pin,17,ink,false,5,true);
            for (int i=0;i<stages;i++)
            {
                float a = i*step-Mathf.Pi*.5f;
                face.DrawArc(pin,17,a+.09f,a+step-.09f,18,
                    i<area.StagesCleared ? GameUi.Mint : new("4a6079"),3,true);
            }
        }
        else if (selected) face.DrawCircle(pin,17,edge,false,2,true);
        face.DrawCircle(pin,12,cleared ? GameUi.Mint : edge,cleared,cleared ? -1 : 2,true);
        if (button.Disabled)
        {
            face.DrawArc(pin+Vector2.Up,4,Mathf.Pi,Mathf.Tau,12,edge,2,true);
            face.DrawRect(new(pin+new Vector2(-5,-1),10,7),edge);
        }
        else if (cleared)
            face.DrawPolyline([pin+new Vector2(-6,0),pin+new Vector2(-2,4),pin+new Vector2(6,-5)],ink,3,true);
        else if (area.Visits > 0)
            face.DrawCircle(pin,6,edge,true,-1,true);
        else face.DrawString(GameUi.Display,pin+new Vector2(-4,6),"?",fontSize:17,modulate:GameUi.Cream);
    }

    public override void _Draw()
    {
        var kind = _site?.DestinationType ?? DestinationType.Planet;
        bool planet = kind is DestinationType.Planet or DestinationType.BarrenPlanet or DestinationType.MineralWorld;
        var center = Size*new Vector2(Chart ? .5f : _sector != null ? .69f : .53f,.5f);
        float radius = Radius;
        if (_arrival!=null)
        {
            center = Size*new Vector2(.84f-.043f*_approach,.3f);
            radius = Size.Y*.87f;
        }
        if (radius <= 0) return;
        // The expedition preview shows the craft facing the selected site.
        // Leave the drill, Bridge chart and sector views at their own scale.
        if (_ship!=null)
        {
            center.X = Size.X*(Rocky ? .75f : .775f);
            radius = Mathf.Min(radius,Size.X*(Rocky ? .113f : planet ? .123f : .095f));
        }
        var skySize = new Vector2(3,1)*Mathf.Max(Size.X/3,Size.Y);
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("09111e"));
        DrawTextureRect(_sky,new Rect2((Size-skySize)*.5f,skySize),false,new Color(1,1,1,.63f));
        var random = new System.Random((int)(_site?.Seed ?? 19));
        for (int i=0;i<100;i++)
            DrawCircle(new Vector2(random.NextSingle(),random.NextSingle())*Size,
                .35f+random.NextSingle()*.6f,new Color("a4c7ee"),true,-1,true);
        for (int i=0;i<(Chart || _ship!=null ? 5 : 19);i++)
        {
            var point = new Vector2(random.NextSingle(),random.NextSingle())*Size;
            DrawLine(point,point+new Vector2(1,-.23f)*random.Next(20,90),new Color(i%3==0 ? GameUi.Rust : _accent,.36f),1,true);
        }
        for (int i=1;i<=4;i++)
            DrawArc(center,radius*(1+i*.38f),0,Mathf.Tau,128,new Color(_accent,.22f),1,true);
        if (_ship!=null)
        {
            bool docked = _site==null;
            float w = Mathf.Min(Size.X*(docked ? .94f : .58f),Size.Y*(docked ? 3 : 2));
            var pos = Size*new Vector2(docked ? .5f : .296f,.51f);
            DrawTextureRect(_ship,new Rect2(pos-new Vector2(w*.5f,w*.25f),new Vector2(w,w*.5f)),false);
            if (docked) return;
        }
        var tint = _accent.Lerp(Colors.White,.24f);
        if (planet)
        {
            var size = new Vector2(3.6f,2.7f)*radius;
            DrawTextureRect((Rocky ? _cratered : _ringed).GetTexture(),new Rect2(center-size*.5f,size),false,
                kind==DestinationType.BarrenPlanet ? new Color("d28e73") : _site!=null ? Colors.White : tint);
            if (Rocky)
            {
                // Place a small companion on the second orbital line, fixed for this site.
                var moon = center + Vector2.FromAngle(random.NextSingle()*.54f-.27f)*radius*(Chart ? 1.44f : 1.76f);
                DrawTextureRect(_cratered.GetTexture(),new Rect2(moon-size*.12f,size*.24f),false,new("b5d6ff"));
            }
        }
        else
        {
            var craft = kind switch
            {
                DestinationType.RivalShip => _warships[Faction.Owner(_site)],
                DestinationType.Asteroid => _belt,
                DestinationType.AbandonedShip => _wreck,
                _ => _station
            };
            var size = new Vector2(4.6f,2.3f)*(Chart ? Mathf.Min(radius,Size.X*.225f) : radius);
            if (FrameCraft)
            {
                // The hulls occupy up to 31% of the portrait width in height.
                // The station's taller antennae fit between the inner pins.
                float gap = Size.Y-2*MarkerInset-MarkerHeight-4;
                size.X = Mathf.Min(size.X,Mathf.Max(1,gap/.31f));
                size.Y = size.X*.5f;
            }
            DrawTextureRect(craft,new Rect2(center-size*.5f,size),false);
        }

        if (_mining is { } ore)
        {
            var marker = center+Vector2.FromAngle(-.53f)*radius*1.38f;
            DrawCircle(marker,15,GameUi.Ink,true,-1,true);
            DrawCircle(marker,15,EquipmentArt.Mineral(ore),false,1.5f,true);
            EquipmentArt.Symbol(this,ore.ToString(),marker,22);
        }
        if (_arrival!=null)
        {
            float w = Mathf.Min(316,Size.X*.44f);
            var ship = Size*new Vector2(.53f+.12f*_approach,.6f);
            DrawTextureRect(_arrival,new Rect2(ship-new Vector2(w*.5f,w*.25f),new Vector2(w,w*.5f)),false);
            GameUi.Wash(this,new(0,0,Size.X*.68f,Size.Y),GameUi.Ink,new Color(GameUi.Ink,0));
            DrawString(GameUi.Italic,new(18,27),$"SECTOR  {_sector.Sector+1:00}   /   ARRIVAL",fontSize:14,modulate:_accent);
            DrawString(GameUi.Italic,new(16,64),Campaign.Sectors[_sector.Sector].ToUpperInvariant(),fontSize:31,modulate:GameUi.Cream);
            DrawString(GameUi.Body,new(18,91),Campaign.Conditions[_sector.Sector],fontSize:16,modulate:GameUi.Paper);
            DrawString(GameUi.Italic,new(18,114),Campaign.Progress(_sector),fontSize:13,modulate:GameUi.Mint);
            return;
        }
        if (_sector != null)
        {
            DrawColoredPolygon([Vector2.Zero,new(379,0),new(326,Size.Y),new(0,Size.Y)],new Color(GameUi.Ink,.89f));
            DrawLine(new(383,0),new(330,Size.Y),GameUi.Rust,4,true);
            DrawString(GameUi.Italic,new(24,37),$"SECTOR  {_sector.Sector+1:00}",fontSize:16,modulate:GameUi.Amber);
            DrawString(GameUi.Italic,new(22,78),Campaign.Sectors[_sector.Sector].ToUpperInvariant(),fontSize:32,modulate:GameUi.Cream);
            DrawString(GameUi.Body,new(24,106),Campaign.Conditions[_sector.Sector],fontSize:16,modulate:GameUi.Paper);
            DrawString(GameUi.Italic,new(24,142),Campaign.Progress(_sector).ToUpperInvariant(),fontSize:13,modulate:GameUi.Cyan);
            GameUi.Meter(this,new(24,152,275,7),Campaign.AreaClears,Mathf.Min(_sector.Objective,Campaign.AreaClears),GameUi.Cyan);
            return;
        }
        if (!Chart || _site == null) return;
        if (_scan<1)
        {
            // Sweep behind the live markers. Pins stay at their final hit
            // positions and the player can launch on the first frame.
            float x = _scan*(Size.X+58);
            GameUi.Wash(this,new(x-58,28,58,Size.Y-56),new Color(tint,0),new Color(tint,.21f));
            DrawLine(new(x,28),new(x,Size.Y-28),new Color(tint,.76f),1.5f);
            for (int i=0;i<_markers.Count;i++)
            {
                var button = _markers[i];
                if (!button.Visible) continue;
                var pin = button.Position+PinOffset(i);
                float t = (x-pin.X)/115;
                if (t>=0 && t<1) DrawArc(pin,16+17*t,0,Mathf.Tau,40,new Color(tint,1-t),2,true);
            }
        }
        var band = new Color(GameUi.Ink,.9f);
        DrawRect(new(0,0,Size.X,28),band);
        DrawRect(new(0,Size.Y-28,Size.X,28),band);
        DrawString(GameUi.Italic,new(10,20),_site.DisplayName.ToUpperInvariant(),fontSize:16,modulate:GameUi.Cream);
        int cleared = _site.Areas.Take(_count).Count(a => a.Clears>0);
        DrawString(GameUi.Italic,new(0,19),$"{cleared}/{_count} CLEARED",HorizontalAlignment.Right,Size.X-10,13,GameUi.Mint);
        DrawString(GameUi.Italic,new(0,Size.Y-9),Faction.Control(_site).ToUpperInvariant(),
            HorizontalAlignment.Center,Size.X,14,Faction.Rival(_site) != null ? GameUi.Amber : tint);
    }
}
