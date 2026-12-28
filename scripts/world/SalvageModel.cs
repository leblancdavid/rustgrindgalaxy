using Godot;

internal partial class SalvageModel : Node3D
{
    internal readonly Node3D Intact = new() { Name = "Intact" };
    private MeshInstance3D[] _pieces;

    internal SalvageModel() => AddChild(Intact);

    internal void Seat(LootProp loot, float kick = 0)
    {
        // Grow from the deck, including on a grade. The area origin varies
        // with the generated height and can even be below the surface.
        float foot = loot.Type switch { LootType.Crate => 12, LootType.Scrap => 8.5f, _ => 9 };
        Intact.Scale = new(1.28f + .17f*kick, 1.28f - .28f*kick, 1.22f);
        Intact.Position = Vector3.Up * (foot * Intact.Scale.Y - loot.FloorDepth - .7f);
    }

    internal void Shatter(PlaceholderModels models, LootProp loot, CombatFeedback feedback, bool reduced)
    {
        if (reduced) Hide();
        if (!Visible) return;
        float age = loot.ShatterElapsed;
        if (_pieces == null)
        {
            feedback.BreakSalvage(Intact.GlobalPosition, loot);
            _pieces = new MeshInstance3D[loot.FragmentCount];
            for (int i=0;i<_pieces.Length;i++)
                _pieces[i] = models.SalvageFragment(this,loot,i);
        }
        Intact.Visible = age < .067f;
        if (Intact.Visible) Seat(loot,Mathf.Sin(age*63));
        for (int i=0;i<_pieces.Length;i++)
        {
            var fragment = loot.Fragment(i);
            var part = _pieces[i];
            float depth = (i%3-1) * (4 + 10*Mathf.Sin(Mathf.Min(age*5,Mathf.Pi)));
            part.Position = new(fragment.Position.X,-fragment.Position.Y,depth);
            part.Rotation = new(fragment.Rotation*.7f,i*1.3f+fragment.Rotation*.4f,-fragment.Rotation);
            part.Transparency = 1-fragment.Modulate.A;
        }
    }
}

public sealed partial class PlaceholderModels
{
    internal MeshInstance3D SalvageFragment(Node3D parent,LootProp loot,int i)
    {
        MeshInstance3D part;
        if (loot.Type == LootType.MineralPatch)
        {
            part = Cowl(parent,default,new(4,9+i,5),loot.OreColor(i),finish:FinishMap.Prism,profile:Quartz);
        }
        else if (loot.Type == LootType.Scrap && i==0)
        {
            part = new MeshInstance3D { Mesh = ScrapGear(), MaterialOverride = _hardware, Scale = Vector3.One*.78f };
            parent.AddChild(part);
        }
        else if (loot.Type == LootType.Scrap)
        {
            part = Cowl(parent,default,new(7,4+i%3,6),i%2==0 ? ArmorDetails.Brass : ArmorDetails.Iron,
                profile:i%2==0 ? Collar : Casting);
        }
        else
        {
            bool strap = i%3==1;
            part = Cowl(parent,default,strap ? new(4,15,3) : new(13,6,5),
                strap ? ArmorDetails.Brass : i%2==0 ? Steel : ArmorDetails.Alloy,
                finish:strap ? FinishMap.Braid : FinishMap.Bulkhead,profile:Casting);
        }
        part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return part;
    }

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
        _lighting.LightSalvage(position+new Vector3(0,4,container ? 23 : 12),SalvageTint(source),
            container ? 56 : 36,fade*(container ? 2.65f : 2.1f));
    }

    private void FieldPack(Node3D root, Scenery parts, Color alloy)
    {
        var leather = new Color("703831");
        var fabric = alloy.Lerp(new Color("d78a4c"),.71f);
        Cowl(root,new(0,-1,0),new(26,22,19),leather,finish:FinishMap.Canvas);
        Cowl(root,default,new(24,20,21),fabric,finish:FinishMap.Canvas);
        Cowl(root,new(0,10,0),new(9,29,10),fabric.Lightened(.16f),Mathf.Pi/2,FinishMap.Canvas,Collar);
        parts.Part(new(0,5,10),new(23,9,5),leather,finish:FinishMap.Canvas);
        parts.Part(new(0,5.7f,11),new(22,8,4),fabric.Lightened(.09f),finish:FinishMap.Canvas);
        for (int s=-1;s<=1;s+=2)
        {
            // The webbing returns behind the roll and under the pack.
            Cowl(root,new(s*7,10,0),new(10,3,11),Gold,Mathf.Pi/2,FinishMap.Braid,Collar);
            parts.Part(new(s*7,-1.45f,0),new(2.6f,22.7f,22.5f),ArmorDetails.Brass,finish:FinishMap.Braid);
            parts.Part(new(s*7,3.2f,11.5f),new(2.6f,14,5),ArmorDetails.Brass,finish:FinishMap.Braid);
            parts.Part(new(s*7,-2,13.6f),new(5,4.6f,1.4f),Ink);
            parts.Part(new(s*7,-2,14.3f),new(4,3.4f,1),ArmorDetails.Alloy);
            parts.Part(new(s*7,-2,15),new(2,1.6f,.6f),leather);
            parts.Part(new(s*13,-4,2),new(6.4f,13,14),leather,s*.09f,finish:FinishMap.Canvas);
            parts.Part(new(s*13,1,4),new(7,4,13),alloy,s*.09f,finish:FinishMap.Canvas);
            parts.Part(new(s*13,-1,10),new(2.4f,4,2),ArmorDetails.Brass);
        }
        parts.Part(new(0,-6,11),new(10,5,2),leather,finish:FinishMap.Canvas);
        parts.Part(new(0,2,11.9f),new(8,8,4.2f),Ink,Mathf.Pi/4);
        Box(root,new(0,2,14.3f),new(5,5,1),Gold,Mathf.Pi/4);
        parts.Part(new(0,2,15),new(2,2,1),Ice,Mathf.Pi/4);
    }

    private ArrayMesh _pressureDial;

    private void PressureTank(Node3D root, Scenery parts, Color body)
    {
        Cowl(root,default,new(21,31,21),body.Lerp(ArmorDetails.Brass,.43f),
            Mathf.Pi/2,FinishMap.Copper,Vessel);
        for (int s=-1;s<=1;s+=2)
        {
            Cowl(root,new(s*13,0,0),new(23,4,23),Ink,Mathf.Pi/2,FinishMap.Carbon,Collar);
            Cowl(root,new(s*9,0,0),new(22,3,22),Gold,Mathf.Pi/2,profile:Collar);
            parts.Part(new(s*11,-9.6f,0),new(8,5,18),Steel);
            parts.Part(new(s*11,-9.6f,0),new(4,2,19),Ink);
            parts.Part(new(s*6,9,0),new(3,7,6),Ink,-s*.16f);
            Cowl(root,new(s*15,0,0),new(14,3,14),Steel,Mathf.Pi/2,profile:Collar);
            Cowl(root,new(s*16,0,0),new(8,2,8),Ink,Mathf.Pi/2,profile:Collar);
        }
        parts.Part(new(0,13,0),new(14,2.1f,4),ArmorDetails.Alloy);
        parts.Part(new(-3,5,9),new(3,7,5),Steel);
        parts.Part(new(-3,8,10),new(7,2,3),new("d76535"));
        // A pressure dial and a separate cargo seal remain legible at ride scale.
        if (_pressureDial == null)
        {
            using var dial = new ArmorDetails();
            var center = new Vector2(-3,0);
            dial.Disc(Ink,12.5f,center,6,5);
            dial.Disc(ArmorDetails.Brass,13.4f,center,5.3f,1.6f);
            dial.Disc(Ice,13.6f,center,4.4f,1,ArmorDetails.Mark.Dial);
            _pressureDial = dial.Bake();
        }
        Fit(root,_pressureDial);
        parts.Part(new(5,0,10.5f),new(6,6,3),Ink,Mathf.Pi/4);
        Box(root,new(5,0,12),new(4,4,1),Gold,Mathf.Pi/4);
    }
}
