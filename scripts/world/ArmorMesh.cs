using Godot;

public sealed partial class PlaceholderModels
{
    private ArrayMesh _armor;

    // Bevel the two end caps so a moving light catches the edges.
    private static ArrayMesh ArmorMesh()
    {
        using var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetSmoothGroup(uint.MaxValue);
        Vector3[] rim = {
            new(-.32f,.5f,.5f), new(.32f,.5f,.5f), new(.5f,.27f,.5f), new(.5f,-.27f,.5f),
            new(.32f,-.5f,.5f), new(-.32f,-.5f,.5f), new(-.5f,-.27f,.5f), new(-.5f,.27f,.5f)
        };
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            tool.AddVertex(a);
            tool.AddVertex(b);
            tool.AddVertex(c);
        }
        var depth = Vector3.Forward;
        for (int i = 0; i < rim.Length; i++)
        {
            var a = rim[i];
            var b = rim[(i+1)%rim.Length];
            var inset = new Vector3(.85f,.81f,1);
            var side = new Vector3(1,1,.77f);
            var frontA = a*side;
            var frontB = b*side;
            var backA = (a+depth)*side;
            var backB = (b+depth)*side;
            Face(Vector3.Back*.5f,a*inset,b*inset);
            Face(depth*.5f,(b+depth)*inset,(a+depth)*inset);
            Face(b*inset,a*inset,frontA);
            Face(b*inset,frontA,frontB);
            Face(frontB,frontA,backA);
            Face(frontB,backA,backB);
            Face(backB,backA,(a+depth)*inset);
            Face(backB,(a+depth)*inset,(b+depth)*inset);
        }
        tool.GenerateNormals();
        return tool.Commit();
    }

    internal MeshInstance3D Hull(Node3D parent, Vector3 p, Vector3 size, Color color, float tilt = 0)
    {
        var part = Box(parent,p,size,color,tilt);
        part.Mesh = _armor ??= ArmorMesh();
        return part;
    }

}
