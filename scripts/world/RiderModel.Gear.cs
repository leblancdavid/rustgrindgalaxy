using Godot;
using System.Collections.Generic;
using static ArmorDetails;

internal sealed partial class RiderModel
{
    // No inventory IDs in the mesh cache. Two items with the same machining
    // and trim share geometry even when their rolls or levels differ.
    private readonly record struct Fitting(MineralType? Mineral, int Trim)
    {
        internal static Fitting For(MineralType mineral,ModuleRarity rarity) =>
            new(mineral,rarity switch {
                ModuleRarity.Unique => 3, ModuleRarity.Legendary => 2,
                ModuleRarity.Rare or ModuleRarity.Epic => 1, _ => 0 });

        internal static Fitting For(PlayerLoadout kit,ModuleType slot) =>
            kit?.GetModule(slot) is { Gear: { } gear } item ? For(gear.Mineral,item.Rarity) : default;
    }

    private enum Mount { Brow, Shoulder, Chest, Jet }
    private readonly PlaceholderModels _parts;
    private readonly MeshInstance3D _glass;
    private static readonly Dictionary<(Mount,Fitting),ArrayMesh> Fittings = new();
    private readonly Dictionary<Node3D,MeshInstance3D> _worn = new();
    internal MineralType? DriveMineral => _outfit?.Board.Mineral;

    private void Dress(Fitting visor,Fitting hull,Fitting board)
    {
        void Attach(Node3D parent,Mount joint,Fitting piece)
        {
            _worn.TryGetValue(parent,out var part);
            if (piece.Mineral == null)
            {
                part?.Hide();
                return;
            }
            if (!Fittings.TryGetValue((joint,piece),out var shape))
                Fittings[(joint,piece)] = shape = Machine(joint,piece.Mineral.Value,piece.Trim);
            if (part == null)
            {
                _worn[parent] = part = _parts.Fit(parent,shape);
                part.SetInstanceShaderParameter(SkyReturn,_skyReturn);
                part.Name = joint.ToString();
            }
            else
            {
                part.Mesh = shape;
                part.Show();
            }
        }

        Attach(_head,Mount.Brow,visor);
        _glass.Scale = visor.Mineral switch {
            MineralType.Cinder or MineralType.Umbra => new(17.5f,3.55f,20.1f),
            MineralType.Azure or MineralType.Lumen => new(17.4f,5.1f,20),
            _ => new(16.8f,4.65f,19.7f) };
        Attach(_torso,Mount.Chest,hull);
        foreach (var arm in _arms) Attach(arm,Mount.Shoulder,hull);
        foreach (var vane in _vanes) Attach(vane,Mount.Jet,board);
        _form = Profile(board,_field);
        (_boardSurface,_board.Mesh) = BuildDeck(_form);
    }

    internal static ArrayMesh DropBoard(GearItem item,ShaderMaterial field) =>
        BuildDeck(Profile(Fitting.For(item.Gear.Mineral,item.Rarity),field)).Mesh;

    private static DeckForm Profile(Fitting board,ShaderMaterial field)
    {
        DeckForm form = board.Mineral switch {
            MineralType.Cinder => new(5.1f,8,2.9f), MineralType.Verdant => new(4.6f,4,2.35f),
            MineralType.Azure => new(2.25f,5,2.1f), MineralType.Solar => new(3.8f,9,2.7f),
            MineralType.Lumen => new(3.2f,4,2.05f), MineralType.Umbra => new(5.65f,7,2.35f),
            _ => Standard };
        if (board.Trim == 3) form = form with { Rise = form.Rise+1.45f };
        field.SetShaderParameter("profile",new Vector4(form.Rise,form.Power,
            board.Mineral is { } m ? 1+(int)m : 0,board.Trim));
        return form;
    }

    private static ArrayMesh Machine(Mount joint,MineralType mineral,int trim)
    {
        using var part = new ArmorDetails(paired:true);
        var enamel = EquipmentArt.Mineral(mineral);
        var deep = enamel.Lerp(Iron,.53f);
        var edging = trim >= 2 ? Brass : Alloy;
        // Heavy housings, swept blades and flared fins read from either side.
        float rake = mineral switch {
            MineralType.Cinder => 1, MineralType.Verdant => 5, MineralType.Azure => 7,
            MineralType.Solar => 2, MineralType.Lumen => 3, _ => 6 };
        float lift = mineral switch {
            MineralType.Cinder => 2, MineralType.Verdant => 4, MineralType.Azure => 1,
            MineralType.Solar => 5, MineralType.Lumen => 2.5f, _ => 5.5f };
        switch (joint)
        {
            case Mount.Brow:
                part.Plate(deep,9.86f,4,new(-7,4),new(2,6),new(10,4),new(12.4f,2.7f),new(-4,2.45f));
                part.Bar(edging,10,new(-2,3.1f),new(10,3.26f),.69f);
                part.Plate(enamel,9.3f,3,new(-9-rake,4+lift),new(-5,6),new(1,4),new(-6,1));
                if (trim>0)
                {
                    part.Plate(deep,8,2,new(-7-rake,6+lift+trim),new(-3,7),new(1,5),new(-6,4));
                    part.Bar(edging,8.3f,new(-6-rake,5.7f+lift+trim),new(-3,6.5f),.73f);
                }
                if (trim==3) part.Plate(edging,2,2,new(-5,7),new(-4,13),new(5,8),new(6,6));
                break;
            case Mount.Shoulder:
                part.Plate(deep,4.95f,4,new(-6-rake*.45f,3+lift*.5f),new(-3,6.2f),new(3,5),
                    new(5.4f,2),new(4,.1f),new(-3.5f,.6f));
                part.Bar(enamel,5.14f,new(-3,3.5f),new(3.3f,2.7f),1.4f);
                part.Hinge(new(-.65f,.55f),5.45f,2.22f);
                if (trim>0) part.Bar(edging,5.3f,new(-3,4.8f),new(1,4.3f),.76f);
                if (trim==3) part.Plate(edging,4.2f,3,new(-11,8),new(-3,6),new(-3,3),new(-8,4));
                break;
            case Mount.Chest:
                // Frame the parcel seal, leaving the center of the breastplate open.
                part.Plate(deep,7.7f,2.5f,new(5,3),new(9,3.4f),new(11,.7f),new(8,-5),new(5,-5));
                part.Bar(enamel,7.98f,new(10,.5f),new(7.8f,-4.1f),1.4f);
                part.Bar(edging,6.4f,new(7,-5.5f),new(9,-3),.77f,2);
                if (trim>0) part.Bar(edging,7.3f,new(7,2.7f),new(10.3f,.9f),1.1f,3);
                if (trim==3) part.Plate(Brass,6,6,new(4,-7),new(8,-6),new(7,-9),new(3,-10));
                break;
            case Mount.Jet:
                part.Plate(Carbon,5.85f,4,new(-1.6f,0),new(1.6f,0),new(2.1f,-4),new(.1f,-5.2f),new(-1.9f,-4));
                part.Hinge(default,6.3f,1.58f);
                part.Bar(enamel,6.1f,new(-1.8f,-3.9f),new(1.8f,-3.9f),1.1f,6.1f);
                if (trim>0) part.Bar(edging,6.2f,new(-1.42f,-2.45f),new(1.42f,-2.45f),.6f);
                if (trim==3) part.Bar(enamel,6.3f,new(-1,-1),new(-3,-4),1.2f);
                break;
        }
        return part.Bake();
    }

    private float _previewTime, _nextFrame;
    internal void TurnPreview(float dt,bool steady)
    {
        _previewTime += dt;
        if (_previewTime < _nextFrame) return;
        _nextFrame = _previewTime+1f/24;
        float phase = _previewTime*1.32f;
        _rider.Rotation = Vector3.Up*(.36f*Mathf.Sin(phase));
        _torso.Position = Vector3.Up*(.66f*Mathf.Sin(phase*2));
        _head.Rotation = Vector3.Up*(-.09f-StanceYaw-.18f*Mathf.Sin(phase-.4f));
        _board.Rotation = new(.28f*Mathf.Sin(phase*1.5f),.28f*Mathf.Sin(phase),.09f*Mathf.Sin(phase*2));
        _field.SetShaderParameter("clock",steady ? 0 : _previewTime);
        _visor.SetShaderParameter("travel",.14f*Mathf.Sin(phase));
        _portrait.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
}
