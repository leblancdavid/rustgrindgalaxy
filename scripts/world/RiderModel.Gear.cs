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

    private enum Mount { Brow, Shoulder, Chest, Jet, VisorFrame, HullFrame }
    private readonly PlaceholderModels _parts;
    private readonly MeshInstance3D _glass;
    private static readonly Dictionary<(Mount,Fitting),ArrayMesh> Fittings = new();
    private readonly Dictionary<Node3D,MeshInstance3D> _worn = new();
    internal MineralType? DriveMineral => _outfit?.Board.Mineral;
    private MeshInstance3D[] _caseLights;

    internal void LoadCase(int tip)
    {
        var cargo = _parts.Fit(_pack,PlaceholderModels.FreightCase(worn:true));
        cargo.Name = "FreightCase";
        cargo.Position = new(-23,1,0);
        cargo.Scale = new(.62f,.7f,.79f);
        cargo.Rotation = Vector3.Back*-.18f;
        _caseLights = new MeshInstance3D[MissionRunData.FullTip];
        for (int i=0;i<_caseLights.Length;i++)
        {
            // Through lenses read on either face when Ren turns around.
            var lamp = _parts.Strip(cargo,new(4*i-8,7,0),new(2.45f,2.7f,20.6f),GameUi.Cyan);
            lamp.Name = $"Tip{i+1}";
            _caseLights[i] = lamp;
        }
        SetCaseLights(tip);
    }

    internal void SetCaseLights(int tip)
    {
        for (int i=0;i<_caseLights.Length;i++) _caseLights[i].Visible = i<tip;
    }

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
            var shape = Hardware(joint,piece);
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
        _glass.Scale = LensSize(visor.Mineral);
        Attach(_torso,Mount.Chest,hull);
        foreach (var arm in _arms) Attach(arm,Mount.Shoulder,hull);
        foreach (var vane in _vanes) Attach(vane,Mount.Jet,board);
        _form = Profile(board,_field);
        (_boardSurface,_board.Mesh) = BuildDeck(_form);
    }

    private static Vector3 LensSize(MineralType? mineral) => mineral switch {
        MineralType.Cinder or MineralType.Umbra => new(17.5f,3.55f,20.1f),
        MineralType.Azure or MineralType.Lumen => new(17.4f,5.1f,20),
        _ => new(16.8f,4.65f,19.7f) };

    private static ArrayMesh Hardware(Mount joint,Fitting piece)
    {
        if (!Fittings.TryGetValue((joint,piece),out var shape))
            Fittings[(joint,piece)] = shape = Machine(joint,piece.Mineral.Value,piece.Trim);
        return shape;
    }

    // The inventory shows the front of a detached part. Keep the same lens
    // aspect, fin angles and trim as the side profiles on the moving rig.
    internal static Vector3 DropLens(MineralType mineral) => LensSize(mineral)*new Vector3(1.85f,1.94f,.73f);

    internal static ArrayMesh DropFrame(GearItem item) =>
        Hardware(item.Type==ModuleType.Visor ? Mount.VisorFrame : Mount.HullFrame,
            Fitting.For(item.Gear.Mineral,item.Rarity));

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
                part.TrimmedPlate(deep,edging,9.86f,3.4f,new(-7,4),new(1,6.36f),new(8.7f,4.67f),
                    new(11.42f,3.1f),new(11.12f,2.56f),new(-4,2.45f));
                part.Bar(Seal,9.98f,new(-2,3.14f),new(10,3.26f),1.07f);
                part.Bar(edging,10.13f,new(-2,3.14f),new(10,3.26f),.57f);
                part.Disc(Carbon,10,new(.8f,4.78f),.9f);
                part.Disc(edging,10.15f,new(.8f,4.78f),.57f,.4f,Mark.Bolt);
                var tip = new Vector2(-9-rake,4+lift);
                part.Plate(enamel,9.3f,3,tip,new(-5,6),new(1,4),new(-6,1));
                part.Bar(deep,9.48f,tip.Lerp(new(-6,3),.17f),new(-6.5f,3.5f),.59f);
                if (trim>0)
                {
                    part.Plate(deep,8,2,new(-7-rake,6+lift+trim),new(-3,7),new(1,5),new(-6,4));
                    part.Bar(edging,8.3f,new(-6-rake,5.7f+lift+trim),new(-3,6.5f),.73f);
                }
                if (trim==3) part.Plate(edging,2,2,new(-5,7),new(-4,13),new(5,8),new(6,6));
                break;
            case Mount.Shoulder:
                var wing = new Vector2(-6-rake*.45f,3+lift*.5f);
                part.TrimmedPlate(deep,edging,4.95f,3.28f,wing,new(-3,6.2f),new(2.27f,5.37f),
                    new(3.94f,4.1f),new(4.91f,2.02f),new(4,.36f),new(-3.5f,.6f));
                part.Bar(Carbon,5.06f,wing.Lerp(new(-2,3),.19f),new(-2.7f,3),1.16f);
                part.Bar(edging,5.23f,wing.Lerp(new(-2,3),.31f),new(-2.7f,3),.51f);
                part.Bar(enamel,5.14f,new(-3,3.5f),new(3.3f,2.7f),1.4f);
                part.Hinge(new(-.65f,.55f),5.45f,2.22f);
                part.Disc(enamel,5.88f,new(-.65f,.55f),.79f,.46f,Mark.Lens);
                part.Grille(Carbon,5.29f,1,new(3.15f,1.38f),2.2f,1.33f);
                if (trim>0) part.Bar(edging,5.3f,new(-3,4.8f),new(1,4.3f),.76f);
                if (trim==3) part.Plate(edging,4.2f,3,new(-11,8),new(-3,6),new(-3,3),new(-8,4));
                break;
            case Mount.Chest:
                // Frame the parcel seal, leaving the center of the breastplate open.
                part.TrimmedPlate(deep,edging,7.7f,2.5f,new(5,3),new(8.25f,3.4f),new(9.68f,2.77f),
                    new(11,.7f),new(8,-5),new(5,-5));
                part.Bar(Seal,7.84f,new(10,.5f),new(7.8f,-4.1f),2.1f);
                part.Bar(enamel,7.98f,new(10,.5f),new(7.8f,-4.1f),1.4f);
                part.Disc(edging,8.06f,new(6.4f,-3.92f),.53f,.69f,Mark.Bolt);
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
            case Mount.VisorFrame:
                part.Plate(Seal,7.62f,4,new(-5,-8),new(-2,-3.72f),new(2,-3.72f),new(5,-8));
                part.Grille(Iron,7.94f,1, new(0,-6.44f),5.3f,2.36f);
                if (trim==3) part.Plate(Brass,3.7f,4,new(-5,7),new(0,11.5f),new(5,7));
                for (int s=-1;s<=1;s+=2)
                {
                    var pivot = new Vector2(s*15.8f,.1f);
                    var blade = new Vector2(s*(17+rake*.57f),6.6f+lift);
                    part.TrimmedPlate(deep,edging,5.1f,2.66f,new(s*11,4),blade,new(s*18,-4),new(s*15,-6));
                    part.Bar(enamel,5.35f,blade.Lerp(pivot,.23f),pivot,1.3f);
                    part.Plate(Carbon,6.55f,3,new(s*8,7.2f),new(s*13,7.85f),new(s*18.4f,3.56f),
                        new(s*17,-5.3f),new(s*12,-7.45f),new(s*12.3f,1.84f));
                    part.Bar(edging,6.74f,new(s*9.86f,6.66f),new(s*15,5.1f),.89f);
                    part.Hinge(pivot,6.93f,3.57f,4);
                    part.Disc(enamel,7.45f,pivot,1.76f,.64f,Mark.Lens);
                    part.Bar(deep,6.3f,new(s*4,-6.3f),new(s*12.4f,-5.85f),1.92f,3.4f);
                    if (trim>0) part.Bar(edging,6.45f,new(s*5,-6.24f),new(s*11,-5.92f),.63f);
                }
                break;
            case Mount.HullFrame:
                part.Grille(Iron,7.71f,2,new(0,-7.58f),8.69f,4.41f);
                part.Bar(Carbon,7.22f,new(-6,-11.64f),new(6,-11.64f),2.74f,3);
                part.Bar(edging,7.41f,new(-4.74f,-11.64f),new(4.74f,-11.64f),.82f);
                for (int s=-1;s<=1;s+=2)
                {
                    var hub = new Vector2(s*14,6.7f);
                    var point = new Vector2(s*(16.7f+rake*.6f),10.3f+lift*.86f);
                    part.TrimmedPlate(deep,edging,6.88f,3.6f,point,new(s*17.68f,4.3f),new(s*13,2),
                        new(s*10,8),new(s*11.1f,11.1f));
                    part.Bar(enamel,7.1f,point.Lerp(hub,.23f),hub,1.3f);
                    part.Hinge(hub,7.39f,3.46f);
                    part.Disc(enamel,7.91f,hub,1.18f,.48f,Mark.Lens);
                    part.Plate(Carbon,8.14f,4,new(s*12.1f,2.5f),new(s*9,-7.6f),
                        new(s*5.74f,-5.36f),new(s*9.1f,1.95f));
                    part.Bar(enamel,8.34f,new(s*10.34f,1.42f),new(s*8.1f,-4.55f),1.14f);
                    if (trim>0) part.Bar(edging,8.38f,new(s*8.14f,-1.56f),new(s*10.78f,-2.56f),1.07f);
                    if (trim==3) part.Plate(Brass,5.5f,6,new(s*12.5f,9),new(s*11.7f,16),new(s*18,10));
                }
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
