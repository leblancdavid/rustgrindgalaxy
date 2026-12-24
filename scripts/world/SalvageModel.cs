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
