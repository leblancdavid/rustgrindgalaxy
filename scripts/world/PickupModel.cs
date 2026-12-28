using Godot;
using System.Collections.Generic;

// The area or mission owns the item. Only this collision-free model survives collection.
internal partial class PickupModel : Node3D
{
    internal Color Tint;
    internal bool Scrap;
    internal MeshInstance3D Glow;
    private bool _pulling;
    private Vector3 _offset;
    private float _age, _pullTime;
    private float _reveal;
    private ShaderMaterial _transport;

    internal void Follow(Vector3 last, float time, float dt, bool steady, bool pulling, CombatFeedback feedback)
    {
        float phase = steady ? 0 : time*3 + Position.X*.018f;
        Position += Vector3.Up * (4 + 2*Mathf.Sin(phase));
        float turn = Scrap ? .55f*Mathf.Sin(phase) : 2*time;
        Rotation = steady ? Vector3.Zero : new(0,turn,.13f*Mathf.Sin(phase));
        if (pulling && !steady)
        {
            // A little trailing distance keeps the pull legible on fast passes.
            if (_pulling) Position += (last-Position).LimitLength(26)*Mathf.Exp(-19*dt);
            feedback.Tractor(Position,Tint);
        }
        _pulling = pulling && !steady;
    }

    internal void Capture(Vector3 pack)
    {
        _offset = Position - pack;
        _pullTime = Mathf.Clamp(_offset.Length() * .004f, .07f, .17f);
    }

    internal void Reveal(Vector3 origin, Vector3 pack)
    {
        _reveal = .85f;
        _offset = (origin-pack).LimitLength(130);
        Position = pack + _offset;
    }

    internal bool Absorb(Vector3 pack, float dt, Shader shader, CombatFeedback feedback, GameSettings settings)
    {
        // Hold the silhouette above the rider for a beat even on a fast pass.
        if (_reveal > 0)
        {
            _reveal -= dt;
            float t = settings.ReducedMotion ? 1 : 1 - Mathf.SmoothStep(.42f,.85f,_reveal);
            Position = pack + _offset.Lerp(new(0,54,10),t);
            Rotation = new(0,settings.ReducedMotion ? 0 : .44f*Mathf.Sin(7*_reveal),.12f);
            if (_reveal > 0) return true;
            Capture(pack);
        }
        if (settings.ReducedMotion) return false;
        _age += dt;
        float scan = Mathf.Max(0, (_age-_pullTime)/.22f);
        if (scan >= 1 || Position.DistanceSquaredTo(pack) > 150*150) return false;

        // Follow the posed backpack through jumps, turns and flips. Lift the
        // item just in front of the suit along the orthographic view axis.
        float pull = Mathf.SmoothStep(0,_pullTime+.085f,_age);
        var p = pack + _offset*(1-pull) + Vector3.Up*(8*Mathf.Sin(Mathf.Pi*pull));
        Position = p + MissionView3D.RideBasis.Z*((15-p.Z)*Mathf.SmoothStep(0,.08f,_age));
        Glow.Transparency = Mathf.SmoothStep(0,.55f,scan);
        if (scan > 0)
        {
            if (_transport == null)
            {
                _transport = new ShaderMaterial { Shader = shader };
                var rgb = Tint.SrgbToLinear();
                _transport.SetShaderParameter("tint",new Vector3(rgb.R,rgb.G,rgb.B));
                foreach (MeshInstance3D part in GetChildren())
                {
                    if (part == Glow) continue;
                    part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                    part.MaterialOverride = _transport;
                }
            }
            _transport.SetShaderParameter("dim",settings.ReducedFlash);
            _transport.SetShaderParameter("sweep",new Vector4(Position.X,Position.Y,Position.Z,scan));
        }
        feedback.Tractor(Position,Tint,scan);
        return true;
    }
}

public sealed partial class PlaceholderModels
{
    internal PickupModel GearDrop(GearItem item)
    {
        var tint = EquipmentArt.Mineral(item.Gear.Mineral);
        var root = new PickupModel { Name = item.Type+"Drop", Tint = tint };
        root.Glow = SalvageGlow(root,tint,65,55);
        var trim = ArmorDetails.Alloy;
        var dark = ArmorDetails.Carbon;
        switch (item.Type)
        {
            case ModuleType.Visor:
                Cowl(root,default,new(34,16,11),dark,profile:LensShell);
                Cowl(root,new(0,6,0),new(31,4,12),trim,profile:LensShell);
                Cowl(root,default,new(29,8,13),tint,profile:LensShell).MaterialOverride = CrystalTip(tint);
                Hull(root,new(0,-5,0),new(7,6,14),dark,Mathf.Pi/4);
                foreach (int side in new[] { -1,1 })
                    Cowl(root,new(16*side,0,0),new(5,10,10),tint,profile:Bracer);
                break;
            case ModuleType.Hull:
                Cowl(root,new(0,-2,0),new(19,22,12),dark);
                Cowl(root,new(0,6,0),new(24,12,17),tint,profile:Breastplate).PrintPanel(PanelPrint.Chest);
                foreach (int side in new[] { -1,1 })
                {
                    Cowl(root,new(13*side,8,0),new(10,10,13),trim,-side*.4f,profile:ShoulderCap)
                        .PrintPanel(PanelPrint.Vent);
                    Cowl(root,new(6*side,-6,0),new(8,14,15),tint,-side*.32f,profile:Bracer);
                    PairAcrossHull(Hull(root,new(6*side,3,8),new(13,4,3),dark,side*.35f));
                }
                var seal = Hull(root,new(0,1,9.5f),new(5,5,2),tint,Mathf.Pi/4);
                PairAcrossHull(seal);
                seal.MaterialOverride = CrystalTip(tint);
                break;
            case ModuleType.Board:
                var field = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/EnergyBoard.gdshader") };
                field.SetShaderParameter("mineral",tint);
                field.SetShaderParameter("opacity",1f);
                field.SetShaderParameter("power",.55f);
                root.AddChild(new MeshInstance3D { Mesh = RiderModel.BoardMesh(), MaterialOverride = field,
                    Rotation = new(.45f,0,.27f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                break;
        }
        return root;
    }

    internal readonly Shader Transport = GD.Load<Shader>("res://scripts/world/Transport.gdshader");
    private readonly Dictionary<Color,StandardMaterial3D> _crystalTips = new();
    private readonly ShaderMaterial _salvageGlow = new() {
        Shader = GD.Load<Shader>("res://scripts/world/SalvageGlow.gdshader")
    };

    // Keep the glass and chest seal legible under track lamps and in shadow.
    private Material CrystalTip(Color tint)
    {
        if (!_crystalTips.TryGetValue(tint,out var material))
            _crystalTips[tint] = material = new StandardMaterial3D {
                AlbedoColor = tint.Darkened(.48f), MetallicSpecular = .1f,
                EmissionEnabled = true, Emission = tint, EmissionEnergyMultiplier = 1.42f
            };
        return material;
    }

    internal void SetSalvageLight(float time, GameSettings settings)
    {
        _salvageGlow.SetShaderParameter("clock",settings.ReducedMotion || settings.ReducedFlash ? 0 : time);
        _salvageGlow.SetShaderParameter("dim",settings.ReducedFlash);
    }

    private MeshInstance3D SalvageGlow(Node3D parent, Color tint, float width, float height, float y = 0)
    {
        var glow = new MeshInstance3D {
            Name = "Halo", Mesh = _halo, MaterialOverride = _salvageGlow,
            Scale = new(width,height,1), Position = Vector3.Up*y,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(glow);
        var rgb = tint.SrgbToLinear();
        glow.SetInstanceShaderParameter("tint",new Vector3(rgb.R,rgb.G,rgb.B));
        return glow;
    }
}
