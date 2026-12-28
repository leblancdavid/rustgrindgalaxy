using Godot;
using System;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    // One unobstructed example of each assembly, under the same light.
    internal static Node3D RegionalSamples()
    {
        var stage = new Node3D();
        foreach (var zone in Enum.GetValues<Biome>())
        {
            var region = MissionRoute.Regions[(int)zone];
            var body = new Color(region.Ground).Darkened(.14f);
            var sample = new Scenery(SurfaceMaps.Scenery,GroundFinish(zone));
            var kind = RegionalProp(zone);
            sample.Draw(kind,Vector3.Zero,1,body,new Color(region.Accent).Lerp(body,.27f));
            sample.Attach(stage,Casting,kind.ToString());
        }
        return stage;
    }

    // Compare reservations to individual rendered pieces. A single bounding
    // box around the whole rotor would include empty space between blades.
    internal bool CheckFootprints()
    {
        var regional = new HashSet<Form>();
        foreach (var zone in Enum.GetValues<Biome>())
            if (!regional.Add(RegionalProp(zone))) return false;
        var row = new SceneryRow();
        float seam = MissionRoute.Width;
        if (!row.Place(Form.Derrick,seam-38,1)) return false;
        row.Advance(seam);
        if (row.Place(Form.Windmill,seam+76,1) || row.Place(Form.Pine,seam+45,1) ||
            !row.Place(Form.Windmill,seam+83,1) || !row.Place(Form.Pine,seam+232,1) ||
            !row.Place(Form.Fir,seam+255,1)) return false;
        ReserveGantry(440,425,184);
        ReserveSignal(1160,29);
        if (_backdrop.Place(Form.Palm,580,1) || _deckProps.Place(Form.Stack,256,.6f) ||
            !_deckProps.Place(Form.Drum,440,.3f) || _deckProps.Place(Form.Grass,1170,.2f) ||
            _frontLip.Place(Form.Scrap,1190,.12f)) return false;
        // The dummy renderer discards the individual instance transforms.
        if (DisplayServer.GetName()=="headless") return true;
        bool valid = true;
        int count = 0;
        foreach (var form in Enum.GetValues<Form>())
        {
            var (left,right,wild) = Footprint(form);
            if (!wild) count++;
            float min = 0, max = 0;
            for (int sample=0;sample<(wild ? 96 : 16);sample++)
            {
                var origin = new Vector3(sample*31,0,-94);
                var layer = new Node3D();
                var frame = new Scenery();
                Landmark(layer,frame,form,origin,1,Steel,Ice);
                frame.Attach(layer,Casting);
                foreach (var part in layer.FindChildren("*","MultiMeshInstance3D",true,false))
                {
                    if (part.Name=="VistaLights") continue; // Translucent halos.
                    var group = (MultiMeshInstance3D)part;
                    var batch = group.Multimesh;
                    var box = batch.Mesh.GetAabb();
                    for (int i=0;i<batch.InstanceCount;i++)
                    {
                        var local = batch.GetInstanceTransform(i);
                        for (int k=0;k<8;k++)
                        {
                            var v = local*box.GetEndpoint(k);
                            float a = v.X-origin.X, b = a;
                            if (group.HasMeta("mechanism"))
                            {
                                float pivot = group.Position.X-origin.X;
                                if (form==Form.Derrick)
                                {
                                    // The hanging load is widest at a swing limit.
                                    a = pivot+v.Rotated(Vector3.Back,Angle(form,-Mathf.Pi/2)).X;
                                    b = pivot+v.Rotated(Vector3.Back,Angle(form,Mathf.Pi/2)).X;
                                }
                                else
                                {
                                    float radius = new Vector2(v.X,v.Y).Length();
                                    a = pivot-radius;
                                    b = pivot+radius;
                                }
                            }
                            min = Mathf.Min(min,Mathf.Min(a,b));
                            max = Mathf.Max(max,Mathf.Max(a,b));
                        }
                    }
                }
                layer.Free();
            }
            if (min>=-left-.01f && max<=right+.01f && min<0 && max>0) continue;
            GD.PushError($"{form}: geometry {min}..{max} outside reservation {-left}..{right}");
            valid = false;
        }
        GD.Print($"Checked {count} constructed and {Enum.GetValues<Form>().Length-count} natural scenery footprints, including moving parts and tile seams.");
        return valid && count>=17;
    }
}
