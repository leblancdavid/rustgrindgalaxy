using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private enum Flight { Moth, Butterfly, Dragonfly, Beetle, Ray, Owl, Raptor, Bird, Bat, Jelly }
    private enum Walker { Mouse, Lizard, Hare, Fox, Ibex, Crab, Tortoise, Cat, Penguin, Panda }
    private record WildlifePair(string Flier,Flight Flight,Color Wing,Color Mark,
        string Animal,Walker Walker,Color Coat,Color Trim);

    // Row order in tools/WildlifeTextures.py. Eyes have a smooth, clear finish.
    private enum AnimalSurface { Eyes = -1, Fur, Brush, Feathers, Scales, Shell, Chitin, Skin, Membrane }
    private static Texture2DArray _coats;
    private readonly Dictionary<AnimalSurface,ShaderMaterial> _animalFinishes = new();

    private MeshInstance3D AnimalPart(Node3D parent,ArrayMesh mesh,AnimalSurface finish,bool airborne=false)
    {
        if (!_animalFinishes.TryGetValue(finish,out var material))
        {
            _coats ??= SurfaceMaps.Layers("Wildlife",8);
            _animalFinishes[finish] = material = new ShaderMaterial {
                Shader = GD.Load<Shader>("res://scripts/world/Wildlife.gdshader") };
            material.SetShaderParameter("coats",_coats);
            material.SetShaderParameter("coat_layer",(int)finish);
        }
        var part = Fit(parent,mesh,castShadow:!airborne);
        part.MaterialOverride = material;
        return part;
    }

    private void FlightParts(Node3D actor,ArrayMesh[] rig,Flight kind)
    {
        var wings = kind switch
        {
            Flight.Ray or Flight.Jelly => AnimalSurface.Skin,
            Flight.Bird or Flight.Owl or Flight.Raptor => AnimalSurface.Feathers,
            _ => AnimalSurface.Membrane
        };
        var body = kind switch
        {
            Flight.Butterfly or Flight.Moth or Flight.Bat => AnimalSurface.Fur,
            Flight.Dragonfly or Flight.Beetle => AnimalSurface.Chitin,
            _ => wings
        };
        AnimalPart(actor,rig[0],wings,airborne:true);
        AnimalPart(actor,rig[1],wings,airborne:true);
        AnimalPart(actor,rig[2],body,airborne:true);
    }

    // Wildlife keeps its markings when a different faction controls the area.
    private static readonly Dictionary<Biome,WildlifePair> Fauna = new()
    {
        [Biome.Industrial] = new("Soot moth",Flight.Moth,new("543949"),new("efa751"),
            "Yard mouse",Walker.Mouse,new("9d7666"),new("f3b18c")),
        [Biome.Station] = new("Ribbon moth",Flight.Moth,new("8067a1"),new("ffb9bd"),
            "Dormouse",Walker.Mouse,new("b6a1b6"),new("f1bacc")),
        [Biome.Jungle] = new("Blue morpho",Flight.Butterfly,new("163e60"),new("53daf5"),
            "Green iguana",Walker.Lizard,new("579f4e"),new("ffd96b")),
        [Biome.Hills] = new("Kestrel",Flight.Raptor,new("975038"),new("f6cc80"),
            "Cottontail",Walker.Hare,new("bc885c"),new("ffbb97")),
        [Biome.Desert] = new("Amber dragonfly",Flight.Dragonfly,new("814431"),new("ffd981"),
            "Fennec fox",Walker.Fox,new("e5ab6a"),new("964736")),
        [Biome.Mountain] = new("Snowy owl",Flight.Owl,new("ebf2f5"),new("677596"),
            "Ibex",Walker.Ibex,new("926453"),new("efcd8b")),
        [Biome.Underwater] = new("Eagle ray",Flight.Ray,new("275985"),new("71e6dc"),
            "Shore crab",Walker.Crab,new("ce5744"),new("ffab69")),
        [Biome.Caves] = new("Pearl moth",Flight.Moth,new("544b83"),new("aee9ed"),
            "Axolotl",Walker.Lizard,new("e4adc6"),new("db5789")),
        [Biome.Ruins] = new("Sun scarab",Flight.Beetle,new("26797a"),new("ffc754"),
            "Painted tortoise",Walker.Tortoise,new("7a9659"),new("edb35c")),
        [Biome.City] = new("Rock pigeon",Flight.Bird,new("67708b"),new("77d1cb"),
            "Tabby cat",Walker.Cat,new("b4ae9f"),new("55485c")),
        [Biome.Asteroid] = new("Comet ray",Flight.Ray,new("716db7"),new("a1f1ff"),
            "Geode crab",Walker.Crab,new("7471aa"),new("8de1ff")),
        [Biome.Barrens] = new("Bearded vulture",Flight.Raptor,new("503d47"),new("e89959"),
            "Horned lizard",Walker.Lizard,new("bb7152"),new("f7ca8e")),
        [Biome.Outpost] = new("Bronze cicada",Flight.Beetle,new("805339"),new("f6dc87"),
            "Jackrabbit",Walker.Hare,new("af8a6d"),new("443d52")),
        [Biome.Hangar] = new("Flying fox",Flight.Bat,new("45394c"),new("d78e55"),
            "Calico cat",Walker.Cat,new("e4d7c5"),new("c26a32")),
        [Biome.GunDeck] = new("Copper moth",Flight.Moth,new("773c3b"),new("f6a070"),
            "Wharf rat",Walker.Mouse,new("746c82"),new("dc9288")),
        [Biome.Reactor] = new("Glass beetle",Flight.Beetle,new("217e83"),new("96fbd6"),
            "Sailfin newt",Walker.Lizard,new("357985"),new("81ffcf")),
        [Biome.Caldera] = new("Ember bat",Flight.Bat,new("663040"),new("ff903c"),
            "Fire salamander",Walker.Lizard,new("403442"),new("ff922b")),
        [Biome.Dynamo] = new("Storm ray",Flight.Ray,new("33427b"),new("ffdc67"),
            "Storm hare",Walker.Hare,new("727aaa"),new("f9d374")),
        [Biome.SunDunes] = new("Golden swallowtail",Flight.Butterfly,new("65394b"),new("ffd555"),
            "Jerboa",Walker.Hare,new("c98750"),new("fab89a")),
        [Biome.Abyss] = new("Drifting medusa",Flight.Jelly,new("8a68b5"),new("f4a7eb"),
            "Spore crab",Walker.Crab,new("71578f"),new("f6a6ec")),
        [Biome.IceFjord] = new("Arctic tern",Flight.Bird,new("daeaf7"),new("436989"),
            "Rockhopper",Walker.Penguin,new("263b57"),new("f3be4b")),
        [Biome.Wildwood] = new("Ruby dragonfly",Flight.Dragonfly,new("923850"),new("ffa78a"),
            "Red panda",Walker.Panda,new("bb5539"),new("66313a"))
    };

    private static int FlightCount(Flight kind,int lane) => kind switch
    {
        Flight.Ray or Flight.Raptor or Flight.Owl or Flight.Jelly => lane==1 ? 2 : 1,
        Flight.Moth or Flight.Butterfly or Flight.Beetle => lane==1 ? 4 : 3,
        _ => lane==1 ? 3 : 2
    };

    private static float FlightSpeed(Flight kind) => kind switch
    {
        Flight.Jelly => 11, Flight.Ray => 19, Flight.Moth or Flight.Butterfly => 23,
        Flight.Dragonfly => 43, Flight.Bird or Flight.Raptor => 52, _ => 34
    };

    private void FlyGroup(Node3D group,Flight kind,int dir,float scatter)
    {
        bool broad = kind is Flight.Ray or Flight.Owl or Flight.Raptor;
        for (int j=0;j<group.GetChildCount();j++)
        {
            var actor = group.GetChild<Node3D>(j);
            float beat = _motionTime*(4.1f+.19f*j)+2.39f*j+dir;
            float bank = Mathf.Sin(beat*.43f);
            float scale = (broad ? 1.17f : 1.12f)-.072f*((j+(dir+1))%3);
            float sway = kind==Flight.Dragonfly ? 8*Mathf.Sin(beat*.97f) : 2*bank;
            float wave = kind is Flight.Butterfly or Flight.Moth ? 8 : 4;
            actor.Position = new(-dir*j*(broad ? 37 : 29)+sway,
                (j%2==0 ? 1 : -1)*(5+scatter*17)+wave*Mathf.Sin(beat*.72f),j*.14f);
            float yaw = dir*((broad ? .32f : .47f)+.09f*bank);
            actor.Basis = new Basis(Vector3.Back,bank*.16f)*new Basis(Vector3.Up,yaw)*Basis.FromScale(Vector3.One*scale);
            float glide = Mathf.SmoothStep(-.58f,.75f,Mathf.Sin(_motionTime*1.55f+dir-j*.47f));
            float flap = kind switch
            {
                Flight.Moth => .32f+.71f*Mathf.Sin(beat*3.2f),
                Flight.Butterfly => .45f+.81f*Mathf.Sin(beat*2.25f)*(.83f+.17f*bank),
                Flight.Dragonfly or Flight.Beetle => .13f+.37f*Mathf.Sin(beat*6.3f),
                Flight.Ray => -.08f+.41f*Mathf.Sin(beat*.54f),
                Flight.Jelly => bank*.19f,
                Flight.Bat => .06f+.69f*Mathf.Sin(beat*2.1f),
                _ => .13f+.79f*Mathf.Sin(beat*(broad ? 1.04f : 1.7f))*glide
            };
            // Rays undulate across the span. Moths and butterflies sweep
            // their wings back as they close them above the thorax.
            float pitch = kind switch
            {
                Flight.Ray => .91f, Flight.Dragonfly or Flight.Beetle => .54f,
                Flight.Butterfly or Flight.Moth => .13f, _ => 0
            };
            float fold = kind is Flight.Butterfly or Flight.Moth ? .86f*flap : 0;
            if (fold!=0) flap *= .44f;
            for (int side=-1;side<=1;side+=2)
            {
                var wing = actor.GetChild<Node3D>(side<0 ? 0 : 1);
                wing.Basis = new Basis(Vector3.Back,side*flap)*new Basis(Vector3.Up,side*fold)*
                    new Basis(Vector3.Right,pitch);
            }
            if (kind==Flight.Jelly)
            {
                float pulse = Mathf.Sin(beat);
                actor.GetChild<Node3D>(2).Scale = new(1-.14f*pulse,1+.18f*pulse,1-.14f*pulse);
            }
        }
    }

    // The two articulated halves precede the body, as on the original birds.
    private ArrayMesh[] RegionalFlight(Biome zone,WildlifePair species)
    {
        var kind = species.Flight;
        var ink = species.Wing;
        var mark = species.Mark;
        var pale = mark.Lerp(Ice,.64f);
        var dark = ink.Darkened(.55f);
        using var body = new ArmorDetails();
        void Oval(Vector3 p,Vector3 size,Color top,Color bottom) => body.Solid(_crown,p,size,top,bottom);
        var rig = new ArrayMesh[3];
        bool insect = kind is Flight.Butterfly or Flight.Moth or Flight.Dragonfly or Flight.Beetle;
        bool owl = kind==Flight.Owl, bat = kind==Flight.Bat;
        if (kind==Flight.Jelly)
        {
            Oval(new(0,1,0),new(11,8,8),ink,mark);
            Oval(new(0,-.76f,0),new(12,2.7f,8.6f),mark,pale);
            for (int k=-2;k<=2;k++)
            {
                Oval(new(k*1.8f,2.1f-.21f*k*k,3.7f-.25f*k*k),new(.85f,1,.84f),pale,mark);
                body.Disc(pale,4.21f-.23f*k*k,new(k*1.96f,-.39f),.27f,.92f);
            }
        }
        else if (kind==Flight.Ray)
        {
            Oval(default,new(8,3.6f,8.7f),ink,pale);
            // Taper the whip from the spine down behind the two fins.
            for (int k=0;k<8;k++)
                Oval(new(0,-k*.59f,-3-k*.78f),new(1.64f-k*.16f,1.81f-k*.14f,2.2f),k<6 ? ink : mark,mark);
        }
        else if (insect)
        {
            float length = kind==Flight.Dragonfly ? 9 : 5;
            Oval(new(0,-1,0),new(kind==Flight.Beetle ? 4 : 1.85f,length,2.3f),ink,mark);
            Oval(new(0,1.46f,1),new(2.63f,2.24f,2.2f),ink,dark);
            if (kind==Flight.Dragonfly)
                for (int j=0;j<3;j++) Oval(new(0,-3.5f-j*1.7f,-j*.57f),new(1.21f,2.4f,1.24f),mark,ink);
        }
        else
        {
            Oval(new(0,-.76f,-.4f),new(4.1f,4.6f,6.4f),ink,owl ? Ice : mark);
            if (zone==Biome.Barrens) Oval(new(0,-.25f,1.46f),new(5.3f,3.75f,3.68f),pale,mark);
            Oval(new(0,.61f,2),new(owl ? 5 : 3.4f,owl ? 4.6f : 3.2f,3.4f),
                bat || zone==Biome.Barrens ? mark : ink,dark);
            body.SetSurfaceData(Bare);
            if (bat)
            {
                Oval(new(0,.01f,3.33f),new(1.98f,1.41f,1.53f),mark,ink);
                Oval(new(0,.34f,3.96f),new(.88f,.61f,.67f),ink,dark);
            }
            else
                body.Plate(new("ed9938"),4.5f,1.6f,
                    new(-.68f,.54f),new(.68f,.54f),new(.26f,-.6f),new(0,-.95f),new(-.26f,-.6f));
        }

        for (int s=-1;s<=1;s+=2)
        {
            Vector2 P(float x,float y) => new(s*x,y);
            body.SetSurfaceData(FineCoat);
            if (kind==Flight.Jelly)
            {
                using var streamers = new ArmorDetails();
                for (int k=0;k<3;k++)
                {
                    var a = P(.7f+k*1.3f,-1);
                    for (int j=0;j<10;j++)
                    {
                        var b = a+P(.47f*Mathf.Sin(.7f*j+k),-1.17f+.235f*k);
                        streamers.Bar(j>=8 ? pale : k%2==0 ? mark : ink,1-k,a,a.Lerp(b,1.16f),.94f-.063f*j,.61f);
                        a = b;
                    }
                    streamers.Solid(_bead,new(a.X,a.Y,.69f-k),new(.68f,1.18f,.68f),pale,mark);
                }
                rig[s<0 ? 0 : 1] = streamers.Bake();
                continue;
            }
            if (insect || kind==Flight.Ray)
            {
                rig[s<0 ? 0 : 1] = PatternedWing(s,zone,species);
                if (insect)
                {
                    body.Bar(ink,.88f,P(.37f,1.9f),P(1.7f,3.8f),.31f,.44f);
                    Oval(new(1.7f*s,3.76f,.79f),new(.64f,.69f,.61f),mark,pale);
                    body.SetSurfaceData(Bare);
                    Oval(new(.89f*s,1.53f,1.71f),new(.96f,1.18f,.94f),mark,dark);
                    body.Disc(ArmorDetails.Seal,2.19f,P(.89f,1.54f),.32f,.38f);
                    body.Disc(Ice,2.27f,P(.81f,1.69f),.12f,.21f);
                    if (kind==Flight.Beetle)
                    {
                        body.SetSurfaceData(default);
                        body.Plate(ink,1.24f,1.8f,P(.62f,1),P(1.6f,1.3f),P(4.3f,-2.8f),P(2,-3.7f));
                        Tuft(body,mark,1.31f,P(1.27f,.52f),P(3.66f,-2.81f),.44f);
                    }
                }
                else
                {
                    Oval(new(s*2.4f,1.15f,2.83f),new(1.23f,1.34f,1.37f),mark,dark);
                    Oval(new(s*2.53f,1.23f,3.42f),new(.66f,.71f,.5f),dark,dark);
                    body.Disc(pale,3.71f,P(2.45f,1.32f),.14f,.32f);
                    body.Plate(ink,4.7f,2.7f,P(1.35f,-.7f),P(2.7f,-.37f),P(3.8f,.84f),P(2.12f,.16f));
                }
                continue;
            }

            bool swift = zone is Biome.IceFjord or Biome.Hills;
            rig[s<0 ? 0 : 1] = FlightWing(s,bat,swift,ink,mark,banded:true);
            if (kind==Flight.Raptor)
            {
                body.Plate(dark,3.58f,1.67f,P(.6f,1.18f),P(1.78f,1.51f),P(1.3f,.47f),P(.81f,-.91f));
                if (zone==Biome.Barrens)
                    body.Plate(dark,3.32f,1.56f,P(0,-.44f),P(.8f,-.42f),P(.24f,-2.84f));
            }
            if (zone==Biome.City)
                body.Plate(mark,2.74f,1,P(0,-1.26f),P(1.89f,-.23f),P(1.47f,-1.58f),P(0,-2));
            if (zone==Biome.IceFjord)
                body.Plate(dark,3.48f,1.67f,P(0,1.28f),P(0,2.25f),P(1.27f,1.77f),P(1.81f,.94f));
            if (bat)
            {
                body.Plate(ink,2.8f,1.67f,P(.33f,1.3f),P(1.85f,3.1f),P(1.56f,.66f));
                body.Plate(mark,2.85f,.7f,P(.77f,1.41f),P(1.67f,2.62f),P(1.36f,1.24f));
            }
            else
                body.Plate(ink,-1.73f,1,P(0,-1.2f),P(1.28f,-1.23f),
                    P(swift ? 2.42f : 1.5f,swift ? -5.3f : -3.9f),P(0,swift ? -2.8f : -3.9f));
            body.SetSurfaceData(Bare);
            if (owl) body.Disc(mark,3.6f,P(1,.8f),1.12f,1.27f);
            body.Disc(owl ? new("ffc568") : pale,3.73f,P(1,.84f),owl ? .79f : .49f,1.1f);
            body.Disc(ArmorDetails.Seal,3.86f,P(1,.84f),owl ? .53f : .32f,.32f);
            body.Disc(Ice,3.91f,P(.9f,.97f),owl ? .19f : .12f,.24f);
        }
        rig[2] = body.Bake();
        return rig;
    }

    private static ArrayMesh PatternedWing(int side,Biome zone,WildlifePair species)
    {
        using var wing = new ArmorDetails(paired:true);
        Vector2 P(float x,float y) => new(side*x,y);
        Color ink = species.Wing, mark = species.Mark, white = mark.Lerp(Ice,.69f);
        if (species.Flight==Flight.Ray)
        {
            float point = zone==Biome.Asteroid ? 4 : 1.4f;
            wing.Plate(ink,.42f,1,P(0,3.7f),P(5,3.1f),P(12,point),
                P(10.42f,Mathf.Lerp(point,-2.3f,.46f)),P(7,-2.3f),P(3.6f,-3.54f),P(0,-4.1f));
            wing.Plate(mark,.5f,.2f,P(3,2.3f),P(5,3.1f),P(12,point),P(7,1.1f));
            if (zone==Biome.Dynamo)
                wing.Plate(mark,.53f,.3f,P(4,.6f),P(6,1.32f),P(8,-1.2f),P(7,-1.61f));
            else
                for (int i=0;i<4;i++) wing.Disc(i%2==0 ? white : mark,.53f,P(4.3f+1.23f*i,-1.06f+.72f*(i%2)),.51f,.26f);
        }
        else if (species.Flight is Flight.Dragonfly or Flight.Beetle)
        {
            float tip = species.Flight==Flight.Dragonfly ? 10 : zone==Biome.Outpost ? 8.8f : 7;
            for (int j=-1;j<=1;j+=2)
            {
                float x = j<0 ? tip*.86f : tip;
                wing.Plate(mark,.23f,.6f,P(.4f,.31f),P(x*.66f,j*2.8f),P(x,j*2.46f),
                    P(x-.32f,j*1.32f),P(x*.54f,j*.41f));
                wing.Bar(ink,.31f,P(1,.18f),P(x-.87f,j*2.03f),.25f,.23f);
                wing.Disc(white,.38f,P(x-1.35f,j*1.68f),.48f,.24f);
            }
        }
        else
        {
            bool butterfly = species.Flight==Flight.Butterfly;
            float rise = butterfly ? 7 : zone==Biome.Caves ? 5.6f : 4.1f;
            if (zone is Biome.SunDunes or Biome.Station)
                wing.Plate(mark,.23f,.6f,P(3,-2.3f),P(5,-2.6f),P(6.35f,-7.87f),P(5,-6.24f));
            wing.Plate(ink,.28f,.6f,P(.42f,0),P(4,1),P(5.66f,-1.63f),P(6,-2.3f),
                P(5.62f,-3.67f),P(4.5f,-4.82f),P(3.24f,-4.95f),P(2,-4.48f),P(1.14f,-3.42f));
            wing.Plate(mark,.36f,.22f,P(1,-.54f),P(4,.2f),P(5,-2.4f),P(3,-3.58f));
            wing.Plate(ink,.44f,1,P(.43f,.33f),P(2.55f,rise*.62f),P(4,rise*.88f),P(6.7f,rise),
                P(7.72f,rise*.97f),P(8.24f,rise*.85f),P(8.58f,rise*.52f),P(8.5f,1),
                P(7.8f,-.45f),P(6,-1.7f),P(2,-1.23f));
            wing.Plate(mark,.53f,.28f,P(1,.2f),P(4.4f,rise*.71f),P(7,rise*.72f),P(7.21f,1),P(5,-.65f));
            wing.Bar(ink,.59f,P(1,.2f),P(7.4f,rise*.51f),.26f,.19f);
            Tuft(wing,ink,.57f,P(3.47f,rise*.21f),P(5.29f,rise*.78f),.21f);
            Tuft(wing,ink,.39f,P(1.54f,-.46f),P(4.57f,-2.64f),.22f);
            wing.SetSurfaceData(Bare);
            for (int k=0;k<4;k++)
                wing.Disc(k==1 ? white : mark,.52f,P(7.85f-.05f*k,rise*(.82f-.17f*k)),.16f+.05f*k,.27f);
            wing.Disc(ink,.64f,P(5.72f,.98f),1.02f,.27f);
            wing.Disc(white,.69f,P(5.72f,1),.56f,.18f);
            wing.Disc(white,.54f,P(3.65f,-2.2f),.64f,.33f);
        }
        return wing.Bake();
    }
}
