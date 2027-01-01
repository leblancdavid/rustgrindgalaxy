using System.Collections.Generic;
using Godot;

public enum LootType
{
    Crate,
    Scrap,
    MineralPatch,
}

public partial class LootProp : Area2D
{
    [Export] public LootType Type = LootType.Crate;
    [Export] public int MinAmount = 1;
    [Export] public int MaxAmount = 3;

    private float _width = 30f;
    private float _height = 24f;
    private Sprite2D _visual;
    private MineralType _mineral = MineralType.Cinder;
    private bool _mineralSet;
    private MineralType _primaryMineral = MineralType.Cinder;
    private MineralType _secondaryMineral = MineralType.Azure;
    private bool _shattered;
    public bool IsShattered => _shattered;
    internal float ShatterElapsed => _shatterElapsed;
    // Distance from the area origin to the deck along the local normal.
    internal float FloorDepth => (_height * .5f - _groundOffset) * Mathf.Cos(Rotation);
    internal int FragmentCount => _debris?.Count ?? 0;
    internal Sprite2D Fragment(int index) => _debris[index].Node;
    internal MineralType OreMineral(int index) => index % 3 == 2 ? _secondaryMineral : _primaryMineral;
    internal Color OreColor(int index) => LevelColorPalette.GetMineralLight(OreMineral(index));
    private float _groundOffset;

    private struct FragmentState
    {
        public Sprite2D Node;
        public Vector2 Velocity;
        public float RotSpeed;
    }

    private List<FragmentState> _debris;
    private float _shatterElapsed;
    private Shadow _shadow;
    private PlayerController _rider;
    private readonly PhysicsShapeQueryParameters2D _query = new() { CollisionMask = 2 };

    private const float DebrisGravity = 640f;
    private const float ShatterDuration = 1.2f;
    private const float PropVisualScale = 1.5f;

    public override void _Ready()
    {
        AddToGroup("breakables");
        _rider = GetTree().GetFirstNodeInGroup("player") as PlayerController;
        _query.Shape = new RectangleShape2D { Size = new Vector2(_width, _height) * PropVisualScale };
        if (_visual == null)
            BuildChildren();
    }

    public override void _Process(double delta)
    {
        if (_shattered)
        {
            UpdateShatter((float)delta);
            return;
        }

        // Only nearby crates need a physics query in the single-rider mission.
        if (IsInstanceValid(_rider) && GlobalPosition.DistanceTo(_rider.GlobalPosition) > 96 + Mathf.Max(_width, _height))
            return;
        if (GetWorld2D()?.DirectSpaceState is not PhysicsDirectSpaceState2D space)
            return;

        _query.Transform = GlobalTransform;
        var hits = space.IntersectShape(_query);
        foreach (var result in hits)
        {
            if (result["collider"].AsGodotObject() is PlayerController player)
            {
                CollectAndShatter(player);
                return;
            }
        }
    }

    public void Initialize(LootType type, float width, float height, int minAmount, int maxAmount, float groundOffset = 5f)
    {
        Type = type;
        _width = width;
        _height = height;
        if (_query.Shape is RectangleShape2D shape) shape.Size = new Vector2(width, height) * PropVisualScale;
        MinAmount = minAmount;
        MaxAmount = maxAmount;
        _groundOffset = groundOffset;

        BuildChildren();
    }

    private void BuildChildren()
    {
        if (_visual != null)
            return;

        var sprite = Type switch
        {
            LootType.Crate => LootVisuals.PickCrate(),
            LootType.Scrap => LootVisuals.PickPile(),
            LootType.MineralPatch => LootVisuals.PickPatch(),
            _ => default,
        };

        _visual = new Sprite2D();
        _visual.Texture = sprite.Art;
        if (sprite.Art != null)
        {
            _visual.Scale = new Vector2(
                _width * PropVisualScale / sprite.Art.GetWidth(),
                _height * PropVisualScale / sprite.Art.GetHeight());
            LootVisuals.AttachGlow(_visual, sprite);
        }
        _visual.Modulate = GetTypeColor();
        AddChild(_visual);

        _shadow = new Shadow
        {
            Name = "Shadow",
            MaxAlpha = 0.35f,
            WidthOverVisual = 0.9f,
        };
        AddChild(_shadow);
        MoveChild(_shadow, 0);
    }

    public void SetMineral(MineralType mineral)
    {
        _mineral = mineral;
        _mineralSet = true;
        if (_visual != null)
            _visual.Modulate = GetTypeColor();
    }

    public void SetMinerals(MineralType primary, MineralType secondary)
    {
        _primaryMineral = primary;
        _secondaryMineral = secondary;
    }

    private Color GetTypeColor()
    {
        return Type switch
        {
            LootType.Crate => new Color(0.80f, 0.60f, 0.42f),
            LootType.Scrap => new Color(0.92f, 0.88f, 0.82f),
            LootType.MineralPatch => GetMineralPatchColor(),
            _ => Colors.White,
        };
    }

    private Color GetMineralPatchColor()
    {
        if (!_mineralSet)
            return new Color(0.85f, 0.80f, 0.50f);

        return LevelColorPalette.GetMineralLight(_mineral);
    }

    public void CollectAndShatter(PlayerController player)
    {
        if (_shattered) return;
        if (player.GetParent() is World world)
            world.Sounds.Play(Type == LootType.MineralPatch ? GameAudio.Cue.Quartz : GameAudio.Cue.Crate,
                pitch:Type == LootType.Scrap ? 1.35f : 1, dx:GlobalPosition.X - player.GlobalPosition.X);
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        var totalAmount = rng.RandiRange(MinAmount, MaxAmount);
        var mouth = ToGlobal(Vector2.Up * (18 - FloorDepth));
        if (Type == LootType.Crate && player.BonusMaterial())
            LootPickup.Spawn(GetParent(), mouth, player, LootPickupType.Mineral, _primaryMineral, 1);

        var count = Type switch
        {
            LootType.MineralPatch => rng.RandiRange(Mathf.Min(3, totalAmount), Mathf.Min(5, totalAmount)),
            LootType.Scrap => rng.RandiRange(1, Mathf.Min(3, totalAmount)),
            _ => rng.RandiRange(Mathf.Min(2, totalAmount), Mathf.Min(4, totalAmount)),
        };

        var amountPerPickup = totalAmount / count;

        for (var i = 0; i < count; i++)
        {
            // Fan the contents out before the magnet takes over. Even equal
            // drops should separate enough to read as distinct silhouettes.
            float lane = i - (count - 1) * .5f;
            var offset = new Vector2(lane * 6 + rng.RandfRange(-2, 2), rng.RandfRange(-5, 5));
            var type = LootPickupType.Mineral;

            if (Type != LootType.MineralPatch)
            {
                var scrapChance = Type == LootType.Scrap ? 0.7f : 0.35f;
                if (rng.Randf() < scrapChance)
                    type = LootPickupType.Scrap;
            }

            var mineral = MineralType.Cinder;
            if (type == LootPickupType.Mineral)
                mineral = rng.Randf() < 0.6f ? _primaryMineral : _secondaryMineral;

            LootPickup.Spawn(GetParent(), mouth + offset, player, type, mineral,
                amountPerPickup + (i < totalAmount % count ? 1 : 0), lane * 53);
        }

        PlayShatter();
    }

    private void PlayShatter()
    {
        _shattered = true;
        _visual.Visible = false;

        var rng = new RandomNumberGenerator();
        rng.Randomize();

        var fragmentCount = Type switch
        {
            LootType.Crate => 6,
            LootType.Scrap => 8,
            LootType.MineralPatch => 5,
            _ => 6,
        };

        var baseColor = GetTypeColor();
        var cols = Mathf.CeilToInt(Mathf.Sqrt(fragmentCount));
        var rows = Mathf.CeilToInt((float)fragmentCount / cols);
        var fragW = _width / cols;
        var fragH = _height / rows;

        _debris = new List<FragmentState>(fragmentCount);
        _shatterElapsed = 0f;

        var used = 0;
        for (var r = 0; r < rows && used < fragmentCount; r++)
        {
            for (var c = 0; c < cols && used < fragmentCount; c++)
            {
                var frag = new Sprite2D();
                frag.Texture = LootVisuals.PickScrap().Art;
                var sizeJitter = rng.RandfRange(0.5f, 0.95f) * PropVisualScale;
                if (frag.Texture != null)
                {
                    frag.Scale = new Vector2(
                        fragW * sizeJitter / frag.Texture.GetWidth(),
                        fragH * sizeJitter / frag.Texture.GetHeight());
                }

                var colorVar = new Color(
                    Mathf.Clamp(baseColor.R + rng.RandfRange(-0.08f, 0.08f), 0f, 1f),
                    Mathf.Clamp(baseColor.G + rng.RandfRange(-0.08f, 0.08f), 0f, 1f),
                    Mathf.Clamp(baseColor.B + rng.RandfRange(-0.08f, 0.08f), 0f, 1f),
                    1f);
                frag.Modulate = colorVar;
                frag.ZIndex = ZIndex + 2;

                var localX = -_width / 2f + fragW * (c + 0.5f);
                var localY = FloorDepth - _height + fragH * (r + 0.5f);
                frag.Position = new Vector2(localX, localY);
                AddChild(frag);

                float side = localX == 0 ? (r == 0 ? 1 : -1) : Mathf.Sign(localX);
                var state = new FragmentState
                {
                    Node = frag,
                    Velocity = new Vector2(
                        localX * 5 + side * rng.RandfRange(30, 78),
                        rng.RandfRange(-189, -122) + r * 32),
                    RotSpeed = side * rng.RandfRange(5, 11),
                };

                _debris.Add(state);
                used++;
            }
        }
    }

    private void UpdateShatter(float delta)
    {
        _shatterElapsed += delta;
        var floorLocalY = FloorDepth - 2;

        for (var i = 0; i < _debris.Count; i++)
        {
            var state = _debris[i];
            state.Velocity.Y += DebrisGravity * delta;
            var newPos = state.Node.Position + state.Velocity * delta;

            if (newPos.Y >= floorLocalY)
            {
                newPos.Y = floorLocalY;
                state.Velocity = state.Velocity.Y > 55
                    ? state.Velocity * new Vector2(.58f, -.36f) : Vector2.Zero;
                state.RotSpeed *= .46f;
            }

            state.Node.Position = newPos;
            state.Node.Rotation += state.RotSpeed * delta;

            state.Node.Modulate = new Color(state.Node.Modulate, 1 - Mathf.SmoothStep(.52f, .95f, _shatterElapsed));

            _debris[i] = state;
        }

        if (_shatterElapsed >= ShatterDuration)
            QueueFree();
    }
}
