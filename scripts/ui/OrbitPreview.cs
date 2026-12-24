using Godot;

// Share the scene's stills across selections, even for a long catalog of sites.
internal partial class OrbitPreview : Control
{
    private readonly Texture2D _sky = GameUi.Nebula;
    private Texture2D _ringed, _cratered, _wreck, _station;
    private DiscoveryRecord _site;
    private Color _accent;
    private bool Rocky => _site is { DestinationType: DestinationType.Planet,
        EnvironmentTheme: EnvironmentTheme.Rocky or EnvironmentTheme.Derelict };

    internal static OrbitPreview Create(Color accent, int height) => new()
    {
        _accent = accent, CustomMinimumSize = new(0,height), ClipContents = true,
        MouseFilter = MouseFilterEnum.Ignore
    };

    public override void _Ready()
    {
        _ringed = GameUi.PlanetTexture(this,Colors.White,(int)CustomMinimumSize.Y*4);
    }

    internal void ShowSite(DiscoveryRecord site, bool drill = false)
    {
        _site = site;
        _accent = EquipmentArt.Mineral(drill ? site.SecondaryMineral : site.PrimaryMineral);
        if (Rocky)
            _cratered ??= GameUi.PlanetTexture(this,Colors.White,(int)CustomMinimumSize.Y*4,cratered:true);
        if (site.DestinationType == DestinationType.AbandonedShip && _wreck == null)
        {
            using var parts = new ArmorDetails();
            ShipDeck.MiningShip(parts);
            _wreck = GameUi.Craft(this,GameUi.Wreck(new PlaceholderModels(),parts.Bake()),26);
        }
        if (site.DestinationType == DestinationType.AbandonedStation && _station == null)
            _station = GameUi.Craft(this,new PlaceholderModels().OrbitalStation(),83);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var kind = _site?.DestinationType ?? DestinationType.Planet;
        bool planet = kind == DestinationType.Planet;
        bool details = _site != null && Size.X >= 420;
        var center = Size*new Vector2(details ? .69f : .53f,.5f);
        float radius = Mathf.Min(Size.X*.22f,Size.Y*.43f);
        var skySize = new Vector2(3,1)*Mathf.Max(Size.X/3,Size.Y);
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("09111e"));
        DrawTextureRect(_sky,new Rect2((Size-skySize)*.5f,skySize),false,new Color(1,1,1,.63f));
        var random = new System.Random((int)(_site?.Seed ?? 19));
        for (int i=0;i<100;i++)
            DrawCircle(new Vector2(random.NextSingle(),random.NextSingle())*Size,
                .35f+random.NextSingle()*.6f,new Color("a4c7ee"),true,-1,true);
        for (int i=1;i<=4;i++)
            DrawArc(center,radius*(1+i*.38f),0,Mathf.Tau,128,new Color(_accent,.22f),1,true);
        var tint = _accent.Lerp(Colors.White,.24f);
        if (planet)
        {
            var size = new Vector2(3.6f,2.7f)*radius;
            DrawTextureRect(Rocky ? _cratered : _ringed,new Rect2(center-size*.5f,size),false,tint);
            if (Rocky)
            {
                // Place a small companion on the second orbital line, fixed for this site.
                var moon = center + Vector2.FromAngle(random.NextSingle()*.94f-.47f)*radius*1.76f;
                DrawTextureRect(_cratered,new Rect2(moon-size*.12f,size*.24f),false,new("b5d6ff"));
            }
        }
        else
        {
            var craft = kind == DestinationType.AbandonedShip ? _wreck : _station;
            var size = new Vector2(4.6f,2.3f)*radius;
            DrawTextureRect(craft,new Rect2(center-size*.5f,size),false);
        }

        if (!details) return;
        string name = kind switch
        {
            DestinationType.AbandonedShip => "Abandoned ship",
            DestinationType.AbandonedStation => "Abandoned station",
            _ => $"{EnvironmentCatalog.GetDisplayName(_site.EnvironmentTheme)} planet"
        };
        var night = new Color("081222");
        float w = center.X-2*radius;
        DrawPolygon([Vector2.Zero,new(w,0),new(w,Size.Y),new(0,Size.Y)],
            [night,new(night,0),new(night,0),night]);
        var text = new Vector2(16,center.Y-4);
        DrawString(MenuArt.Heading,text,name,HorizontalAlignment.Left,-1,15,tint);
        DrawString(ThemeDB.FallbackFont,text+Vector2.Down*22,$"Visits  {_site.TimesVisited}    ·    Clears  {_site.Clears}",
            HorizontalAlignment.Left,-1,13,new("d1e1f3"));
    }
}
