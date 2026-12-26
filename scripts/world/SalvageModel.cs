using Godot;

internal partial class SalvageModel : Node3D
{
    internal readonly Node3D Intact = new() { Name = "Intact" };
    private MeshInstance3D[] _pieces;

    internal SalvageModel() => AddChild(Intact);

    internal void Shatter(PlaceholderModels models, LootProp loot, bool reduced)
    {
        Visible = !reduced;
        if (reduced) return;
        if (_pieces == null)
        {
            Intact.Visible = false;
            _pieces = new MeshInstance3D[loot.FragmentCount];
            for (int i=0;i<_pieces.Length;i++)
            {
                var (size,tint) = loot.Type switch
                {
                    LootType.MineralPatch => (new Vector3(3,7,3),loot.OreColor(i)),
                    LootType.Scrap => (new Vector3(5,3,4),i%3==0 ? ArmorDetails.Brass : ArmorDetails.Iron),
                    _ => (new Vector3(8,3,3),i%2==0 ? ArmorDetails.Brass : ArmorDetails.Alloy)
                };
                bool shard = loot.Type == LootType.MineralPatch;
                var part = models.Hull(this,default,size,tint,finish:shard ? FinishMap.Crystal : null);
                if (shard) part.Mesh = PlaceholderModels.Quartz;
                part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                _pieces[i] = part;
            }
        }
        for (int i=0;i<_pieces.Length;i++)
        {
            var fragment = loot.Fragment(i);
            var part = _pieces[i];
            part.Position = new(fragment.Position.X,-fragment.Position.Y,i%3*3-5);
            part.Rotation = new(fragment.Rotation*.7f,i*1.3f,-fragment.Rotation);
            part.Transparency = 1-fragment.Modulate.A;
        }
    }
}

public sealed partial class PlaceholderModels
{
    private static Color SalvageTint(Node2D source) => source switch
    {
        LootProp { Type:LootType.MineralPatch } ore => ore.OreColor(0),
        LootPickup { PickupType:LootPickupType.Mineral } drop => LevelColorPalette.GetMineralLight(drop.Mineral),
        MineralPickup crystal => LevelColorPalette.GetMineralLight(crystal.Mineral),
        _ => Gold
    };

    internal void LightSalvage(Node2D source,Vector3 position,Vector3 focus)
    {
        float distance = (focus-position).LengthSquared();
        if (distance >= 390*390) return;
        float fade = 1-Mathf.SmoothStep(285,390,Mathf.Sqrt(distance));
        bool container = source is LootProp;
        _lighting.LightSalvage(position+new Vector3(0,4,container ? 19 : 9),SalvageTint(source),
            container ? 51 : 36,fade*(container ? 2.35f : 1.85f));
    }

    private void FieldPack(Node3D root, Scenery parts, Color alloy)
    {
        var leather = new Color("703831");
        var fabric = alloy.Lerp(new Color("d78a4c"),.71f);
        Hull(root,new(0,-1,0),new(26,22,19),leather,finish:FinishMap.Canvas);
        Hull(root,new(0,0,1),new(24,20,19),fabric,finish:FinishMap.Canvas);
        Hull(root,new(0,10,0),new(9,29,10),fabric.Lightened(.16f),Mathf.Pi/2,FinishMap.Canvas).Mesh = _drum;
        parts.Part(new(0,5,10),new(23,9,5),leather,finish:FinishMap.Canvas);
        parts.Part(new(0,5.7f,11),new(22,8,4),fabric.Lightened(.09f),finish:FinishMap.Canvas);
        for (int s=-1;s<=1;s+=2)
        {
            // Straps loop around the roll and buckle below the stitched flap.
            Hull(root,new(s*7,10,0),new(10,3,11),Gold,Mathf.Pi/2,FinishMap.Braid).Mesh = _drum;
            parts.Part(new(s*7,-6,10.6f),new(2.6f,11,2),ArmorDetails.Brass,finish:FinishMap.Braid);
            parts.Part(new(s*7,-10,11.9f),new(2.9f,1.7f,1),leather);
            parts.Part(new(s*7,3.2f,13),new(2.6f,14,1),ArmorDetails.Brass,finish:FinishMap.Braid);
            parts.Part(new(s*7,-2,13.6f),new(5,4.6f,1.4f),Ink);
            parts.Part(new(s*7,-2,14.3f),new(4,3.4f,1),ArmorDetails.Alloy);
            parts.Part(new(s*7,-2,15),new(2,1.6f,.6f),leather);
            parts.Part(new(s*13,-4,2),new(6.4f,13,14),leather,s*.09f,finish:FinishMap.Canvas);
            parts.Part(new(s*13,1,4),new(7,4,13),alloy,s*.09f,finish:FinishMap.Canvas);
            parts.Part(new(s*13,-1,10),new(2.4f,4,2),ArmorDetails.Brass);
            for (int j=0;j<5;j++)
                parts.Part(new(s*(2.1f+j*1.94f),2.5f,13.1f),new(1.1f,.45f,.5f),Ice);
        }
        parts.Part(new(0,-6,11),new(10,5,2),leather,finish:FinishMap.Canvas);
        parts.Part(new(0,2,13.6f),new(8,8,1),Ink,Mathf.Pi/4);
        Box(root,new(0,2,14.3f),new(5,5,1),Gold,Mathf.Pi/4);
        parts.Part(new(0,2,15),new(2,2,1),Ice,Mathf.Pi/4);
    }

    private void PressureTank(Node3D root, Scenery parts, Color body)
    {
        Hull(root,default,new(21,31,21),body.Lerp(ArmorDetails.Brass,.43f),
            Mathf.Pi/2,FinishMap.Copper).Mesh = _drum;
        for (int s=-1;s<=1;s+=2)
        {
            Hull(root,new(s*13,0,0),new(23,4,23),Ink,Mathf.Pi/2,FinishMap.Carbon).Mesh = _drum;
            Hull(root,new(s*9,0,0),new(22,3,22),Gold,Mathf.Pi/2).Mesh = _drum;
            parts.Part(new(s*11,-9.6f,0),new(8,5,18),Steel);
            parts.Part(new(s*11,-9.6f,9),new(4,2,1.5f),Ink);
            parts.Part(new(s*6,9,2),new(3,7,6),Ink,-s*.16f);
            parts.Part(new(s*12,1,10),new(3,9,2),Steel);
            for (int j=-1;j<=1;j++) parts.Part(new(s*12,1+j*2,11),new(2,.8f,1),Ink,.37f);
            parts.Part(new(.8f,s*5,10),new(21,1.8f,2),Ink);
            parts.Part(new(.8f,s*5,11),new(21,.92f,1),ArmorDetails.Brass,finish:FinishMap.Copper);
        }
        parts.Part(new(0,13,2),new(14,2.1f,4),ArmorDetails.Alloy);
        parts.Part(new(-3,5,11),new(3,7,3),Steel);
        parts.Part(new(-3,8,12),new(7,2,2),new("d76535"));
        // A pressure dial and a separate cargo seal remain legible at ride scale.
        parts.Part(new(-3,0,11),new(12,12,4),Ink);
        parts.Part(new(-3,0,13),new(10,10,2),ArmorDetails.Brass);
        parts.Part(new(-3,0,14),new(8,8,1),Ice);
        for (int j=-2;j<=2;j++)
        {
            float a = j*.59f;
            parts.Part(new(-3+3.32f*Mathf.Sin(a),3.32f*Mathf.Cos(a),14.6f),new(.61f,.96f,.45f),Ink,-a);
        }
        parts.Part(new(-2,1,15),new(1,4.5f,.7f),Ink,-.74f);
        parts.Part(new(-3,0,15.3f),new(1.9f,1.9f,1),new("b23b1f"));
        parts.Part(new(5,0,11),new(6,6,2),Ink,Mathf.Pi/4);
        Box(root,new(5,0,12),new(4,4,1),Gold,Mathf.Pi/4);
    }
}
