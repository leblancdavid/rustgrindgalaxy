using Godot;

public partial class GrindRail : Node2D
{
    // The ship creates the first rail before the mission tiles load this same
    // resource. Keep its managed wrapper alive across the scene transition.
    private static PackedScene _scene;
    internal static GrindRail Create()
    {
        _scene ??= GD.Load<PackedScene>("res://scenes/world/GrindRail.tscn");
        return _scene.Instantiate<GrindRail>();
    }

    public enum Surface
    {
        Auto, Girder, Pipe, Cable, Stone, Neon, Wall, Ledge, Vine, IceShelf, Rope,
        Truss, Timber, Geode, Spine, Chain, Induction
    }
    public Surface Finish { get; internal set; }
    internal Surface RenderedFinish { get; set; } = Surface.Girder;
    public const string RailGroupName = "grind_rails";

    [Export] public float Width = 96.0f;
    [Export] public float Height = 10.0f;
    [Export] public float VisualThickness = 8.0f;
    [Export] public float BaseSpeed = 150.0f;
    [Export] public bool Suspended;
    [Export] public float SnapDistanceAbove = 18.0f;
    [Export] public float SnapDistanceBelow = 5.0f;
    [Export] public NodePath NextRailPath;
    [Export] public NodePath PrevRailPath;

    private const float RailTexWidth = 32.0f;
    private const float RailTexHeight = 8.0f;

    private Area2D _area = null!;
    private CollisionShape2D _collisionShape = null!;
    private Polygon2D _poly = null!;
    private Polygon2D _glowPoly = null!;
    private GrindRail? _nextRail;
    private GrindRail? _prevRail;
    private const float WearSeconds = 1.1f;
    private float ReformSeconds => CourseLine>0 ? .68f : 1.5f;
    private GrindRail _wornRoot;
    private float _lineLength;
    private float _wear;
    private float _repair;
    public bool IsWorn => _wornRoot != null;
    // Black Umbra steel uses a cool silver rim so the catch point stays visible
    // against both the caves and the sky. This is also the board's arc color.
    internal static readonly Color StickyTint = new("b7dafa");
    internal static Color Inlay(MineralType mineral) => mineral switch
    {
        MineralType.Cinder => new("ff491c"),
        MineralType.Verdant => new("36ff58"),
        MineralType.Azure => new("36beff"),
        MineralType.Solar => new("ffdf14"),
        MineralType.Lumen => new("fffde7"),
        _ => StickyTint
    };
    internal MineralType? Mineral { get; private set; }
    public int MineralId => Mineral.HasValue ? (int)Mineral.Value : -1;
    public bool IsSticky => Mineral==MineralType.Umbra;
    // Breakaway's worn entry has a motor but no magnetic effects.
    internal bool HasTraction => IsSticky || CourseLine>0;
    // Numbered within this crossing. Ordinary sticky lines have no motor.
    public int CourseLine { get; internal set; }
    internal GrindRail Landing, HighLanding;
    public bool Upper { get; internal set; }
    internal GrindRail Target(float charge) => HighLanding!=null && charge>=RailCourse.HighCharge ? HighLanding : Landing;
    // Progress belongs to the entire line. Joints, reverse travel and catching
    // the same line again cannot grant fresh repairs or another prism.
    private GrindRail _mineralRoot;
    private float _nextPulse;
    private int _charges;
    private const float ChargeDistance = 60;
    internal const int VerdantRepairs = 5;
    public int RepairsRemaining => Mineral==MineralType.Verdant ? _mineralRoot._charges : 0;
    internal bool Spent => _mineralRoot?._charges==0;
    internal float ChargeFraction => !Spent && Mineral is MineralType.Lumen or MineralType.Verdant
        ? 1-_mineralRoot._nextPulse/ChargeDistance : 0;
    internal void MakeMineral(MineralType mineral)
    {
        if (IsWorn || Mineral.HasValue) return;
        _charges = mineral switch { MineralType.Verdant => VerdantRepairs, MineralType.Lumen => 1, _ => -1 };
        _nextPulse = mineral is MineralType.Cinder or MineralType.Azure ? 36 : ChargeDistance;
        for (var span = this; span != null; span = span.NextRail)
        {
            span.Mineral = mineral;
            span._mineralRoot = this;
        }
    }

    internal bool AdvanceMineral(float distance)
    {
        if (_mineralRoot is not { } line || line._charges==0 || Mineral is MineralType.Umbra or MineralType.Solar)
            return false;
        line._nextPulse -= distance;
        if (line._nextPulse>0) return false;
        if (line._charges>0) line._charges--;
        line._nextPulse += Mineral switch { MineralType.Cinder => 80, MineralType.Azure => 150, _ => ChargeDistance };
        return true;
    }
    public bool IsCollapsed => _wornRoot is { _repair: > 0 };
    internal GrindBoost Boost { get; private set; }

    // Keep pads on the tile for prop exclusion and beacon cleanup. Only their
    // supporting span can drop them, even on a line shared by several tiles.
    internal void AddBoost(float tileX)
    {
        var offset = (tileX-Position.X) / Mathf.Cos(Rotation);
        Boost = new GrindBoost { Rail = this, Position = Transform * new Vector2(offset,0), Rotation = Rotation };
        GetParent().AddChild(Boost);
    }

    public float Strain => (_wornRoot?._wear ?? 0) / WearSeconds;
    internal float RepairProgress => 1 - Mathf.Clamp((_wornRoot?._repair ?? 0) / ReformSeconds,0,1);
    internal float LineLength => _wornRoot?._lineLength ?? Width;
    // All bends move with the board, but stored wear alone never moves a line.
    internal float Shake(float time, GrindRail? active) =>
        IsWorn && !IsCollapsed && active?._wornRoot == _wornRoot
            ? .55f*Strain*Strain*Mathf.Sin(time*38) : 0;

    // One budget for the entire line, including bends and cross-tile links.
    internal void MarkWorn()
    {
        if (Mineral.HasValue) return;
        _lineLength = 0;
        for (var span = this; span != null; span = span.NextRail)
        {
            span._wornRoot = this;
            _lineLength += span.Width;
        }
    }

    internal bool GrindThrough(float seconds)
    {
        if (_wornRoot is not { } root) return true;
        if (IsCollapsed) return false;
        root._wear += seconds;
        if (root._wear < WearSeconds) return true;
        Collapse();
        return false;
    }

    internal void Collapse()
    {
        if (_wornRoot is not { } root || IsCollapsed) return;
        // The Breakaway lead-in must be ready again after a missed crossing.
        root._wear = WearSeconds;
        root._repair = (CourseLine>0 ? .32f : 4f) + ReformSeconds;
        root.SetLineAvailable(false);
        root.SetPhysicsProcess(true);
    }

    private void SetLineAvailable(bool available)
    {
        for (var span = this; span != null; span = span.NextRail)
        {
            span.Visible = available;
            span._area.Monitoring = available;
            if (available)
            {
                span.AddToGroup(RailGroupName);
                if (IsInstanceValid(span.Boost)) span.Boost.Restore();
                foreach (var child in span.GetChildren())
                    if (child is RailFragment piece) piece.QueueFree();
            }
            else
            {
                span.RemoveFromGroup(RailGroupName);
                RailFragment.BreakSpan(span);
            }
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        _repair -= (float)delta;
        if (_repair > 0) return;
        _wear = _repair = 0;
        SetLineAvailable(true);
        SetPhysicsProcess(false);
    }
    private readonly float _uvOffset = GD.Randf() * RailTexWidth;
    private readonly bool _uvFlipped = GD.Randf() < 0.5f;

    public GrindRail? NextRail => _nextRail;
    public GrindRail? PrevRail => _prevRail;

    public void SetChainLinks(GrindRail? prev, GrindRail? next)
    {
        _prevRail = prev;
        _nextRail = next;
    }

    public Vector2 StartPoint => ToGlobal(new Vector2(-Width * 0.5f, 0.0f));

    public Vector2 EndPoint => ToGlobal(new Vector2(Width * 0.5f, 0.0f));

    public Vector2 Tangent => (EndPoint - StartPoint).Normalized();

    public float Length => Width;

	public float Angle => Mathf.Atan2(Tangent.Y, Mathf.Abs(Tangent.X));

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        AddToGroup(RailGroupName);
        _nextRail = GetNodeOrNull<GrindRail>(NextRailPath);
        _prevRail = GetNodeOrNull<GrindRail>(PrevRailPath);
        _area = GetNode<Area2D>("Area2D");
        _collisionShape = _area.GetNode<CollisionShape2D>("CollisionShape2D");
        _poly = GetNode<Polygon2D>("Polygon2D");
        _poly.ZIndex = 1;

        _glowPoly = RectGlow.CreateGlow(Width + 6f, Height + 6f, ZIndex + 1);
        AddChild(_glowPoly);

        UpdateVisuals();
        SetVisualTexture(TileTextures.RailMaterial());
        _area.BodyEntered += OnBodyEntered;
        _area.BodyExited += OnBodyExited;
    }

    private void UpdateVisuals()
    {
        if (_collisionShape.Shape is RectangleShape2D rectangle)
        {
            rectangle.Size = new Vector2(Width, Height);
        }

        var hw = Width * 0.5f;
        var hh = Height * 0.5f;
        var bottom = -hh + Mathf.Max(VisualThickness, Height);
        _poly.Polygon = new[]
        {
            new Vector2(-hw, -hh),
            new Vector2(hw, -hh),
            new Vector2(hw, bottom),
            new Vector2(-hw, bottom),
        };
        _poly.UV = new[]
        {
            UvAt(new Vector2(-hw, -hh), hh, bottom),
            UvAt(new Vector2(hw, -hh), hh, bottom),
            UvAt(new Vector2(hw, bottom), hh, bottom),
            UvAt(new Vector2(-hw, bottom), hh, bottom),
        };
    }

    private Vector2 UvAt(Vector2 p, float hh, float bottom)
    {
        var dir = _uvFlipped ? -1f : 1f;
        return new Vector2((dir * p.X + _uvOffset) / RailTexWidth, (p.Y + hh) / (bottom + hh));
    }

    /// <summary>Assigns (or clears, with null) the tiling rail texture material.</summary>
    public void SetVisualTexture(ShaderMaterial? material)
    {
        _poly.Material = material;
    }

    public void ApplyPalette(LevelColorPalette palette, PaletteSlot slot = PaletteSlot.PrimaryLight)
    {
        if (_poly != null)
            _poly.Color = palette.Resolve(slot);

        if (_glowPoly != null && _glowPoly.Material is ShaderMaterial mat)
            mat.SetShaderParameter("glow_color", _poly.Color);
    }

    public bool CanSnap(PlayerController player)
    {
        return TryGetSnapProgress(player.GlobalPosition, out _);
    }

    public float GetSpeed(float railSpeedBonus)
    {
        return BaseSpeed + railSpeedBonus;
    }

    public float GetDistanceToPoint(Vector2 point)
    {
        return Mathf.Abs(ToLocal(point).Y);
    }

    public Vector2 GetLocalPoint(Vector2 point)
    {
        return ToLocal(point);
    }

    public bool TryGetSnapProgress(Vector2 point, out float progress)
    {
        if (IsCollapsed) { progress = 0; return false; }
        var localPoint = ToLocal(point);
        var minX = -Width * 0.5f;
        var maxX = Width * 0.5f;
        var allowedDistance = localPoint.Y <= 0.0f ? SnapDistanceAbove : SnapDistanceBelow;

        progress = Mathf.InverseLerp(minX, maxX, Mathf.Clamp(localPoint.X, minX, maxX));
        return localPoint.X >= minX && localPoint.X <= maxX && Mathf.Abs(localPoint.Y) <= allowedDistance;
    }

    public bool TryGetSweepSnap(Vector2 fromPoint, Vector2 toPoint, out float progress, float snapScale = 1, float extra = 0)
    {
        if (IsCollapsed) { progress = 0; return false; }
        if (TryGetSnapProgress(toPoint, out progress))
        {
            return true;
        }

        if (TryGetSnapProgress(fromPoint, out progress))
        {
            return true;
        }

        var localFrom = ToLocal(fromPoint);
        var localTo = ToLocal(toPoint);
        var minX = -Width * 0.5f;
        var maxX = Width * 0.5f;
        var minY = -SnapDistanceAbove * snapScale - extra;
        var maxY = SnapDistanceBelow * snapScale + extra;

        if (TryClipSegmentToRect(localFrom, localTo, minX, maxX, minY, maxY, out var entryT) == false)
        {
            progress = 0.0f;
            return false;
        }

        var snapPoint = localFrom.Lerp(localTo, entryT);
        progress = Mathf.InverseLerp(minX, maxX, Mathf.Clamp(snapPoint.X, minX, maxX));
        return true;
    }

    public Vector2 GetPointAtProgress(float progress)
    {
        return StartPoint.Lerp(EndPoint, Mathf.Clamp(progress, 0.0f, 1.0f));
    }

    public float GetProgressAtPoint(Vector2 point)
    {
        var localPoint = ToLocal(point);
        return Mathf.InverseLerp(-Width * 0.5f, Width * 0.5f, Mathf.Clamp(localPoint.X, -Width * 0.5f, Width * 0.5f));
    }

    public float GetDownhillSign()
    {
        return Mathf.Sign(Tangent.Dot(Vector2.Down));
    }

    private static bool TryClipSegmentToRect(Vector2 from, Vector2 to, float minX, float maxX, float minY, float maxY, out float entryT)
    {
        entryT = 0.0f;
        var exitT = 1.0f;
        var delta = to - from;

        if (ClipToBoundary(-delta.X, from.X - minX, ref entryT, ref exitT) == false)
        {
            return false;
        }

        if (ClipToBoundary(delta.X, maxX - from.X, ref entryT, ref exitT) == false)
        {
            return false;
        }

        if (ClipToBoundary(-delta.Y, from.Y - minY, ref entryT, ref exitT) == false)
        {
            return false;
        }

        if (ClipToBoundary(delta.Y, maxY - from.Y, ref entryT, ref exitT) == false)
        {
            return false;
        }

        return entryT <= exitT;
    }

    private static bool ClipToBoundary(float p, float q, ref float entryT, ref float exitT)
    {
        if (Mathf.IsZeroApprox(p))
        {
            return q >= 0.0f;
        }

        var ratio = q / p;

        if (p < 0.0f)
        {
            if (ratio > exitT)
            {
                return false;
            }

            if (ratio > entryT)
            {
                entryT = ratio;
            }

            return true;
        }

        if (ratio < entryT)
        {
            return false;
        }

        if (ratio < exitT)
        {
            exitT = ratio;
        }

        return true;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is PlayerController player)
        {
            player.SetNearbyRail(this);
        }
    }

    private void OnBodyExited(Node2D body)
    {
        if (body is PlayerController player)
        {
            player.ClearNearbyRail(this);
        }
    }
}
