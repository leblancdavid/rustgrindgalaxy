using Godot;

public sealed partial class PlaceholderModels
{
    private readonly CylinderMesh _spire = new() { TopRadius = .012f, BottomRadius = .5f, Height = 1, RadialSegments = 7 };
    private readonly CylinderMesh _drum = new() { TopRadius = .5f, BottomRadius = .5f, Height = 1, RadialSegments = 12 };
    private readonly SphereMesh _crown = new() { Radius = .5f, Height = 1, Rings = 4, RadialSegments = 8 };

    // Keep the extra skyline variation independent of the route and weather seeds.
    private void BuildVista(Node3D layer,Vector3 foot,Biome zone,Color haze,Color rock,Color accent)
    {
        var random = new System.Random(_landscapeSeed ^ (int)foot.X);
        var shade = haze.Lerp(rock,.32f);
        var lit = shade.Lerp(accent,.23f);
        var solid = new Scenery();
        var round = new Scenery();
        var peaks = new Scenery();
        float height = random.Next(128,224);
        switch (zone)
        {
            case Biome.Industrial:
            case Biome.Station:
            case Biome.City:
                for (int j=-1;j<=1;j++)
                {
                    float h = height+random.Next(-54,36);
                    var top = foot+new Vector3(j*56,h,j*5);
                    if (zone == Biome.City)
                    {
                        var neon = j==0 ? new Color("ff87c3") : new Color("69dfff");
                        solid.Part(top+Vector3.Down*h/2,new(50,h,22),shade);
                        solid.Part(top+Vector3.Up*8,new(29,17,18),shade);
                        solid.Part(top+new Vector3(-7,24,0),new(2,21,2),lit);
                        solid.Part(top+new Vector3(0,1,12),new(51,3,3),neon);
                        solid.Part(top+new Vector3(22,-28,12),new(3,56,3),neon);
                        for (int row=0;row<9;row++)
                        for (int col=-2;col<=2;col++)
                            if (random.Next(3)!=0)
                                solid.Part(top+new Vector3(col*8,-10-row*12,12),new(4,6,2),
                                    random.Next(5)==0 ? new Color("ffcb85") : rock.Lerp(neon,.29f));
                    }
                    else if (zone == Biome.Station)
                    {
                        var beacon = new Color("beaaff");
                        solid.Part(top+Vector3.Down*h/2,new(20,h,19),shade);
                        solid.Part(top,new(83,16,28),rock);
                        solid.Part(top+new Vector3(0,2,15),new(67,3,3),beacon);
                        for (int s=-1;s<=1;s+=2)
                            solid.Part(top+new Vector3(17*s,-17,0),new(8,37,12),shade,-s*.84f);
                        if (j!=0) continue;
                        for (int i=0;i<12;i++)
                        {
                            float a = i*Mathf.Tau/12;
                            var hub = top+new Vector3(48*Mathf.Cos(a),53+48*Mathf.Sin(a),0);
                            solid.Part(hub,new(11,28,15),rock,a);
                            solid.Part(hub+Vector3.Back*9,new(4,17,3),i%3==0 ? new Color("ffd198") : beacon,a);
                        }
                    }
                    else
                    {
                        float w = j==0 ? 26 : 40;
                        round.Part(top+Vector3.Down*h/2,new(w,h,w),shade);
                        round.Part(top+Vector3.Down*6,new(w+5,9,w+5),rock);
                        round.Part(top+Vector3.Down*15,new(w+2,3,w+2),lit);
                        for (int n=0;n<3;n++)
                            round.Part(top+Vector3.Down*(32+n*30),new(w+3,4,w+3),haze);
                        solid.Part(top+new Vector3(-6,-66,w*.5f),new(3,129,3),rock);
                        solid.Part(top+new Vector3(0,6,0),new(3,16,3),lit);
                    }
                }
                solid.Part(foot+new Vector3(0,69,29),new(247,8,9),shade);
                solid.Part(foot+new Vector3(0,83,29),new(247,2,3),shade);
                for (int i=-7;i<=7;i++) solid.Part(foot+new Vector3(i*16,76,29),new(2,14,3),shade);
                break;
            case Biome.Jungle:
            case Biome.Hills:
                for (int i=-1;i<=1;i++)
                {
                    var tree = foot+new Vector3(i*78,0,i*9);
                    float h = height+random.Next(-52,18);
                    peaks.Part(tree+Vector3.Up*h*.5f,new(26,h*1.2f,21),shade);
                    for (int b=-2;b<=2;b++)
                    {
                        var p = tree+new Vector3(b*20,h-9*b*b,b*7);
                        solid.Part(p+new Vector3(-b*10,-26,0),new(6,68,6),shade,-b*.36f);
                        round.Part(p,new(65,46,49),b%2==0 ? rock : shade);
                        round.Part(p+new Vector3(-6,13,8),new(48,21,41),lit);
                        if (zone==Biome.Jungle)
                            solid.Part(p+new Vector3(17,-39,16),new(2,58,2),shade,.07f*b);
                    }
                }
                break;
            case Biome.Underwater:
            case Biome.Caves:
                for (int i=-3;i<=3;i++)
                {
                    float h = random.Next(63,194);
                    float angle = i*.12f;
                    var p = foot+new Vector3(i*22,h/2,i*4);
                    peaks.Part(p,new(44,h,38),i%2==0 ? rock : shade,-angle);
                    peaks.Part(p+new Vector3(6,12,14),new(10,h*.65f,11),lit,-angle);
                    if (zone==Biome.Caves)
                    {
                        peaks.Part(p+Vector3.Up*225,new(54,h*.78f,39),shade,Mathf.Pi+angle);
                        solid.Part(p+new Vector3(0,h*.17f,19),new(3,h*.48f,4),accent,-angle);
                    }
                    else
                    {
                        for (int s=-1;s<=1;s+=2)
                            solid.Part(p+new Vector3(s*14,12,19),new(6,39,6),lit,-s*.68f);
                        round.Part(p+new Vector3(0,h*.45f,7),new(16,5,16),accent);
                    }
                }
                break;
            case Biome.Mountain:
                for (int i=-1;i<=1;i++)
                {
                    float h = random.Next(145,256);
                    var basePoint = foot+new Vector3(i*103,0,i*12);
                    peaks.Part(basePoint+Vector3.Up*h*.5f,new(186,h,80),shade);
                    peaks.Part(basePoint+Vector3.Up*h*.86f,new(55,h*.29f,25),lit);
                }
                break;
            case Biome.Ruins:
            case Biome.Desert:
                for (int i=-1;i<=1;i++)
                {
                    float h = height+random.Next(-75,10);
                    var basePoint = foot+new Vector3(i*85,0,i*9);
                    peaks.Part(basePoint+Vector3.Up*h*.5f,new(128,h,74),shade);
                    for (int j=0;j<5;j++)
                        solid.Part(basePoint+Vector3.Up*(h-16*j),new(58+j*4,18,40),j==0 ? lit : rock,j*.022f);
                    solid.Part(basePoint+new Vector3(-12,h-38,22),new(8,60,5),shade);
                    if (zone==Biome.Ruins)
                        solid.Part(basePoint+new Vector3(0,h+27,0),new(18,40,17),rock);
                }
                break;
        }
        solid.Attach(layer,_armor ??= ArmorMesh(),"Vista");
        round.Attach(layer,zone is Biome.Jungle or Biome.Hills ? _crown : _drum,"VistaVolume");
        peaks.Attach(layer,_spire,"VistaPeaks");
    }
}
