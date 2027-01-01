using Godot;

public sealed partial class PlaceholderModels
{
    // UV2: extra repeats per span, then the fraction of smooth skin or horn.
    private static readonly Vector2 FineCoat = new(.52f,.18f), Bare = new(.65f,.93f);
    private readonly SphereMesh _bead = new() { Radius = .5f, Height = 1, Rings = 4, RadialSegments = 10 };
    private static ArrayMesh _wisp;

    // A round root tapers to a single swept tip, also seen edge-on during turns.
    private static void Wisp(ArmorDetails part,Color tint,Vector3 root,Vector3 size)
    {
        _wisp ??= Sweep(8,2,false,(-.28f,0,0),(0,.34f,0),(.36f,.38f,-.18f),
            (.64f,.26f,-.41f),(.83f,.14f,-.67f),(1,0,-1));
        part.Solid(_wisp,root,size,tint,tint.Darkened(.09f));
    }

    private static void Tuft(ArmorDetails part,Color color,float z,Vector2 root,Vector2 tip,float width)
    {
        var side = (tip-root).Normalized().Orthogonal()*width;
        var middle = root.Lerp(tip,.37f);
        part.Plate(color,z,Mathf.Min(z,1.19f),root-side*.32f,root+side*.46f,
            middle+side*.43f,tip,middle-side*.38f);
    }

    // Model in profile facing +X. Cache one mesh per joint and use the same
    // ear on both sides so each can swivel independently.
    private AnimalRig BuildAnimal(Biome zone,WildlifePair species,AnimalSurface tailFinish)
    {
        var kind = species.Walker;
        Color coat = species.Coat, trim = species.Trim, dark = coat.Darkened(.51f);
        Color cream = new Color("ffedcd").Lerp(coat,.13f);
        bool lizard = kind==Walker.Lizard;
        bool hare = kind==Walker.Hare;
        bool mouse = kind==Walker.Mouse || zone==Biome.SunDunes;
        bool crab = kind==Walker.Crab;
        float height = kind switch
        {
            Walker.Ibex => 8, Walker.Penguin => 7, Walker.Mouse => 4.6f,
            Walker.Lizard => 3.8f, Walker.Tortoise => 4.2f, Walker.Crab => 5, _ => 6
        };
        using var body = new ArmorDetails(paired:true);
        using var head = new ArmorDetails(paired:true);
        using var tail = new ArmorDetails(paired:true);
        // A crab looks straight out at the camera; the other faces are in profile.
        using var eyes = new ArmorDetails(paired:!crab);
        float eyeHeight = 0;
        ArrayMesh ear = null;
        void Oval(ArmorDetails part,Vector3 center,Vector3 size,Color a,Color b)
            => part.Solid(_crown,center,size,a,b);
        void Eye(float x,float y,float z,float r)
        {
            // The lid closes around the centerline of both eyes together.
            eyeHeight = y;
            eyes.Disc(ArmorDetails.Seal,z,new(x,0),r,1.31f);
            var iris = dark.Lerp(trim,.47f);
            for (int s=-1;s<=1;s+=2)
            {
                Oval(eyes,new(x,0,s*z),new Vector3(1.86f,1.85f,.66f)*r,ArmorDetails.Seal,iris);
                Oval(eyes,new(x+.05f,r*.1f,s*(z+.16f*r)),new Vector3(1.37f,1.42f,.56f)*r,
                    new("1c283e"),ArmorDetails.Seal);
            }
            eyes.Disc(Ice,z+r*.44f,new(x+r*.28f,r*.37f),r*.31f,.23f);
            eyes.Disc(cream,z+r*.38f,new(x-r*.39f,-r*.36f),r*.13f,.22f);
        }

        var neck = new Vector3(4.35f,1.58f,0);
        var hip = new Vector3(-4.65f,.54f,0);
        ArrayMesh brush = null;
        if (crab)
        {
            // Both claws articulate independently of the eyestalks.
            neck = new(4.42f,-.29f,1.8f);
            hip = new(-4.42f,-.29f,1.8f);
            Oval(body,default,new(13,7.2f,9.3f),coat,cream);
            for (int s=-1;s<=1;s+=2)
            {
                var claw = s>0 ? head : tail;
                eyes.Bar(coat,2.55f,new(s*2,1),new(s*2.8f,4),1.27f,1.52f);
                Oval(eyes,new(s*2.8f,4.18f,2),new(2.66f,2.8f,2.7f),cream,trim);
                Oval(eyes,new(s*2.78f,4.41f,3.1f),new(1.68f,1.81f,1.07f),ArmorDetails.Seal,dark);
                eyes.Disc(Ice,3.68f,new(s*2.78f+.24f,4.69f),.29f,.37f);
                claw.Bar(coat,.88f,new(0,0),new(s*3.5f,1.2f),1.72f,1);
                Oval(claw,new(s*4.3f,1.95f,0),new(4.6f,3.9f,3.9f),trim,coat);
                claw.Plate(trim,1.38f,2,new(4*s,2),new(6*s,2),new(6.46f*s,4.72f),
                    new(5.86f*s,6.23f),new(4.97f*s,6.6f),new(5*s,4.9f));
                claw.SetSurfaceData(FineCoat);
                claw.Plate(cream,1.29f,2,new(2.4f*s,2),new(4*s,3),new(3.97f*s,5.71f),
                    new(3.29f*s,5.37f),new(2.62f*s,4.28f));
                Tuft(claw,cream,1.43f,new(5.94f*s,4.21f),new(5.72f*s,5.87f),.31f);
                claw.Disc(cream,1.93f,new(4.99f*s,2.44f),.45f,.65f);
                claw.Disc(cream,1.97f,new(4.24f*s,2.85f),.19f,.65f);
                body.Disc(trim,4.12f,new(3.14f*s,.49f),.65f,.82f);
                body.Disc(cream,3.77f,new(4.11f*s,1.06f),.33f,.84f);
                body.Disc(cream,4.43f,new(2.42f*s,1.13f),.23f,.85f);
                body.Bar(dark,4.72f,new(0,-.51f),new(.97f*s,-.11f),.25f,.44f);
            }
            if (zone==Biome.Asteroid)
                for (int k=-1;k<=1;k++)
                {
                    var crystal = new Vector2(k*2.61f,2);
                    body.Plate(k==0 ? cream : trim,1.16f,2,crystal+new Vector2(-1.6f,0),
                        new(k*4,10-3*Mathf.Abs(k)),crystal+new Vector2(1.6f,0));
                }
            if (zone==Biome.Abyss)
                for (int k=-1;k<=1;k++)
                {
                    float y = k==0 ? 8 : 5;
                    body.Bar(cream,.6f,new(k*2,2),new(k*4,y),1.2f);
                    Oval(body,new(k*4,y,0),new(k==0 ? 6 : 4,3.22f,4.7f),trim,cream);
                }
        }
        else if (kind==Walker.Penguin)
        {
            neck = new(1,5.53f,0);
            hip = new(0,2.17f,0);
            Oval(body,default,new(9.6f,12.6f,8.8f),coat,dark);
            Oval(body,new(1.24f,-.51f,0),new(8.6f,10.7f,7.8f),Ice,cream);
            Oval(head,default,new(8,7.6f,7.75f),coat,dark);
            head.SetSurfaceData(Bare);
            head.Plate(trim,1.46f,1.5f,new(2.9f,.8f),new(6.54f,-.62f),new(5.17f,-1.32f),new(2.5f,-1.47f));
            head.Bar(dark,1.54f,new(3.9f,-.55f),new(6.22f,-.65f),.18f,.47f);
            head.SetSurfaceData(FineCoat);
            head.Plate(trim,3.68f,1.86f,new(2.1f,1),new(-5.3f,3.47f),new(-3.9f,1.7f),new(.7f,.53f));
            head.Plate(trim.Lightened(.42f),3.73f,.74f,new(.37f,1.19f),new(-4.48f,4.86f),new(-3.4f,2.88f));
            head.Plate(Ice,3.71f,1.66f,new(3,-.57f),new(2,-2.7f),new(-.71f,-2.1f),new(1.45f,-1.52f));
            head.Disc(cream,3.96f,new(1.7f,.05f),1.04f,1.4f);
            Eye(1.7f,.05f,4.09f,.74f);
            tail.Plate(coat,4.91f,2.2f,new(1.83f,.32f),new(-.37f,1.14f),
                new(-2.63f,-1.21f),new(-4,-6.79f),new(-.35f,-4.99f));
            tail.Plate(coat.Lightened(.24f),4.97f,.46f,new(1.5f,.11f),new(-.38f,-4.89f),new(-3.23f,-6.13f),new(-1.17f,-4.28f));
            for (int i=0;i<3;i++)
                Tuft(tail,coat.Lightened(.07f*i),5.02f,new(.39f-.83f*i,-.42f-.38f*i),
                    new(-.7f-1.11f*i,-4.17f-.84f*i),1.24f);
        }
        else if (kind==Walker.Tortoise)
        {
            neck = new(6.2f,.58f,0);
            body.SetSurfaceData(Bare);
            Oval(body,new(0,-.89f,0),new(14.3f,4.13f,10.4f),coat,cream);
            Oval(body,new(-.38f,-.42f,0),new(15.2f,2.22f,12),trim,cream);
            body.SetSurfaceData(default);
            using var shell = new SphereMesh { IsHemisphere = true, Radius = .5f, Height = 1,
                RadialSegments = 24, Rings = 16 };
            body.Solid(shell,new(-.44f,0,0),new(14.36f,7.65f,11.79f),coat,dark);
            // The amber rim follows the curve of the shell below the scutes.
            body.SetSurfaceData(Bare);
            for (int i=-2;i<=2;i++)
            {
                float x = i*2.54f-.44f;
                float inner = Mathf.Max(0,Mathf.Abs(i)*2.54f-1.12f)/7.18f;
                float z = 5.98f*Mathf.Sqrt(1-inner*inner);
                body.Plate(trim,z,1.8f,new(x-1.12f,.19f),new(x-.92f,1.27f),new(x,1.98f),
                    new(x+.93f,1.27f),new(x+1.12f,.19f),new(x,-.19f));
                body.Disc(dark,z+.06f,new(x,.92f),.55f,.39f);
                body.Disc(cream,z+.13f,new(x,.97f),.28f,.22f);
            }
            Oval(head,new(2,.41f,0),new(7,5.3f,5.5f),coat,cream);
            head.Bar(trim,2.76f,new(.21f,.24f),new(2.19f,.62f),.68f,1.16f);
            head.Bar(dark,2.15f,new(3.47f,-.51f),new(5.18f,-.31f),.23f,1.45f);
            Eye(3.31f,.88f,2.85f,.88f);
            tail.Plate(coat,.74f,1,new(0,0),new(-4.88f,-1.44f),new(0,-2.1f));
        }
        else if (lizard)
        {
            neck = new(4.43f,.3f,0);
            Oval(body,default,new(12.7f,5.2f,6),coat,cream);
            head.SetSurfaceData(FineCoat);
            Oval(head,new(1.74f,.64f,0),new(8.9f,5.55f,6.98f),coat,cream);
            head.SetSurfaceData(Bare);
            head.Disc(trim,3.51f,new(2.94f,1.36f),1.48f,1.77f);
            Eye(2.97f,1.38f,3.63f,1.03f);
            head.Bar(dark,2.31f,new(4,-.24f),new(5.34f,-.03f),.23f,1.42f);
            head.Disc(dark,2.46f,new(5.29f,1.07f),.23f,1.36f);
            head.Plate(trim,3.42f,1.51f,new(-1.54f,1.06f),new(.43f,1.23f),new(1.93f,.21f),new(.55f,.12f));
            head.Disc(cream,3.47f,new(.68f,.87f),.34f,.66f);
            body.SetSurfaceData(FineCoat);
            for (int i=-2;i<=2;i++)
            {
                float x = 1.85f*i;
                body.Disc(trim,3.04f-.15f*i*i,new(x,i%2==0 ? .68f : -.15f),.67f,.91f);
                if (i!=2) body.Disc(cream,2.84f-.12f*i*i,new(x+.96f,1.19f),.29f,.88f);
                if (zone is Biome.Jungle or Biome.Barrens or Biome.Reactor)
                    body.Plate(i%2==0 ? trim : coat.Lightened(.27f),.69f,1,new(x-1.34f,1),
                        new(x-1.6f,(zone==Biome.Reactor ? 6.37f : 5.16f)-.6f*i*i),new(x+1,1.28f));
            }
            if (zone==Biome.Caves)
                for (int j=-1;j<=1;j++)
                {
                    var tip = new Vector2(-4.15f+j,2.17f+j*2.89f);
                    head.Bar(trim,2.73f,new(-.42f,.94f),tip,.59f);
                    var side = (tip-new Vector2(-.42f,.94f)).Normalized().Orthogonal();
                    for (int k=0;k<3;k++)
                    {
                        var p = tip.Lerp(new(-.42f,.94f),.12f+k*.2f);
                        for (int d=-1;d<=1;d+=2)
                            Tuft(head,trim.Lightened(.08f*k),2.78f,p,p.Lerp(tip,.48f)+side*d*(.68f+.07f*k),.35f);
                    }
                }
            if (zone==Biome.Barrens)
                head.Plate(cream,2.61f,1.5f,new(1,2),new(-2.5f,5.9f),new(-1.2f,1));
            if (zone==Biome.Jungle)
                head.Plate(trim,1.25f,1.4f,new(0,-1),new(2,-1),new(.31f,-3.73f),new(-1.36f,-2));
            brush = AnimalTail(tailFinish,coat,trim,striped:true,(0,0,0),(1,0,2.05f),(4,-.56f,1.83f),
                (7,-.72f,1.17f),(10,-.22f,.84f),(13,1.2f,.64f),(15,3.78f,0));
        }
        else
        {
            bool ibex = kind==Walker.Ibex, panda = kind==Walker.Panda;
            bool fox = kind==Walker.Fox, cat = kind==Walker.Cat;
            bool small = kind==Walker.Mouse;
            float width = small ? 10 : ibex || panda ? 14 : 12;
            float fur = small ? 6.84f : hare ? 9.1f : 8.24f;
            if (small)
            {
                neck = new(3.36f,.61f,0);
                hip = new(-3.84f,.54f,0);
            }
            if (ibex)
            {
                neck = new(5.75f,4.11f,0);
                Oval(body,new(4.7f,1.9f,0),new(5.71f,9,6.76f),coat,cream);
            }
            Oval(body,default,new(width,fur,fur),coat,panda ? dark : cream);
            ear = AnimalEar(zone,species,mouse,cream);
            // Break the smooth outline with short wisps over the shoulders.
            float flank = fur*.5f;
            Oval(body,new(width*.24f,-.34f,0),new(width*.58f,fur*.83f,fur*.91f),
                panda ? dark : coat.Lerp(cream,.39f),panda ? dark : cream);
            Wisp(body,coat,new(1.58f,flank-1.26f,0),new(2.49f,small ? 1.53f : 1.88f,4.1f));
            Wisp(body,coat.Lightened(.043f),new(.13f,flank-1.24f,.23f),new(2.74f,1.53f,3.42f));
            if (panda || fox || ibex)
                Wisp(body,coat,new(-1.64f,flank-1.75f,-.23f),new(2.51f,1.32f,3.15f));
            if (hare || small || fox)
            {
                var guard = coat.Lerp(cream,.36f);
                for (int k=0;k<3;k++)
                {
                    float x = k*1.19f-width*.22f, y = k==1 ? 2.51f : 1.41f;
                    Tuft(body,guard,flank-(k==2 ? .14f : .6f),new(x,y),new(x-1.12f,y-.46f),.43f);
                }
            }
            head.SetSurfaceData(FineCoat);
            Oval(head,new(1.05f,.55f,0),new(7.53f,7.38f,7.2f),coat,cream);
            Wisp(head,coat,new(2.29f,3.04f,0),new(1.99f,1.58f,2.73f));
            float nose = mouse || fox || ibex ? 5.86f : 4.84f;
            Oval(head,new(nose-1.85f,-.36f,0),new(4.43f,3.29f,4.81f),cream,cream);
            var muzzle = mouse || hare || cat ? new Color("dc8b85") : dark;
            head.SetSurfaceData(Bare);
            Oval(head,new(nose,.1f,0),new(1.66f,1.4f,2.16f),muzzle,muzzle.Darkened(.42f));
            head.Disc(muzzle.Lightened(.56f),.95f,new(nose+.27f,.43f),.17f,.56f);
            head.Bar(dark,2.29f,new(nose-2.07f,-.77f),new(nose-.56f,-.94f),.19f,1.46f);
            head.SetSurfaceData(FineCoat);
            if (!ibex)
            {
                // Flared cheek ruff and a few tapered whiskers on either side.
                Tuft(head,cream,3.36f,new(1.64f,-.93f),new(-2.86f,-.51f),1.67f);
                Tuft(head,cream,3.44f,new(1.35f,-1.1f),new(-2.34f,-1.65f),1.37f);
                Tuft(head,cream.Lerp(coat,.13f),3.28f,new(1.64f,-1.42f),new(-1.51f,-2.49f),1.14f);
                if (!panda)
                    for (int i=-1;i<=1;i+=2)
                    {
                        head.Plate(cream,3.37f,.29f,new(2.66f,-.64f),new(nose+.81f,-.56f+i*.69f),new(2.9f,-.86f));
                        head.Disc(coat.Darkened(.31f),3.44f,new(2.74f,-.76f+.32f*i),.15f,.61f);
                    }
            }
            if (panda)
            {
                // White brow and cheek, with a dark tear stripe between them.
                head.Plate(cream,3.49f,1.44f,new(-1.93f,.23f),new(.52f,1.42f),
                    new(3.82f,-.55f),new(.46f,-2.17f),new(-2.06f,-1.41f));
                head.Plate(trim,3.59f,1.42f,new(.06f,-1.74f),new(1.25f,1.44f),
                    new(2.87f,1.17f),new(1.22f,-1.86f));
                Tuft(head,cream,3.37f,new(2.14f,2.89f),new(.28f,2.53f),1.21f);
                Tuft(head,cream,3.38f,new(2.05f,2.93f),new(3.77f,2.07f),1.09f);
            }
            else if (fox || hare || mouse)
            {
                head.Plate(cream,3.09f,1.32f,new(.96f,2.55f),new(2.41f,3.07f),new(3.53f,2.26f),new(2,2.46f));
                if (zone==Biome.Station)
                    head.Plate(dark,3.58f,1.46f,new(-1.64f,1.03f),new(2.64f,2.42f),new(3.27f,.42f),new(1.47f,.17f));
            }
            if (ibex)
            {
                // Swept horns have ridges along the outside of the arc.
                head.SetSurfaceData(Bare);
                var point = new Vector2(.43f,2.64f);
                for (int j=0;j<9;j++)
                {
                    var next = point+Vector2.FromAngle(1.56f+j*.265f)*1.48f;
                    head.Bar(j%2==0 ? trim : trim.Darkened(.16f),2.02f,point,next,2.17f-.19f*j,1.53f);
                    point = next;
                }
                head.SetSurfaceData(default);
                Tuft(head,dark,1.13f,new(2.34f,-1.48f),new(1.64f,-4.86f),2.34f);
                Tuft(head,coat,1.33f,new(2.94f,-1.29f),new(2.37f,-4.29f),1.41f);
            }
            if (cat)
            {
                for (int i=-1;i<=1;i++)
                {
                    var stripe = zone==Biome.Hangar && i==1 ? dark : trim;
                    float z = 4.21f-.18f*i*i;
                    Tuft(body,stripe,z,new(2.2f*i-.9f,2.71f),new(2.2f*i+.63f,-.99f),1.47f);
                    Tuft(body,stripe,z+.04f,new(2.2f*i-.91f,2.37f),new(2.2f*i-.69f,.14f),.86f);
                }
                head.Disc(trim,3.57f,new(1.97f,1.35f),1.64f,1.26f);
                head.Plate(trim,3.09f,1.67f,new(.27f,3.91f),new(1.45f,4.08f),new(1.48f,2.64f));
            }
            Eye(2.26f,1.22f,cat || panda || zone==Biome.Station ? 3.68f : 3.45f,1.06f);
            if (hare && !mouse || ibex)
            {
                Oval(tail,new(-1.5f,.52f,0),new(5.12f,4.72f,4.82f),cream,coat);
                Wisp(tail,cream,new(-1.49f,1.68f,0),new(2.18f,1.25f,3.11f));
                Wisp(tail,cream,new(-2.63f,1.04f,0),new(1.71f,1.02f,2.54f));
            }
            else if (cat)
                brush = AnimalTail(tailFinish,coat,trim,true,(0,0,0),(1,0,1.36f),(4,.38f,1.41f),
                    (6,2,1.2f),(6.6f,5,1.22f),(7,8,1.23f),(8.48f,9.13f,1.14f),(10.62f,9.11f,0));
            else if (fox || panda || zone==Biome.Station)
                brush = AnimalTail(tailFinish,coat,panda ? cream : fox ? dark : trim,panda,
                    (0,0,0),(1,0,1.43f),(4,.1f,2.82f),(6,1.34f,3.22f),
                    (8,3,3.09f),(10.42f,5.2f,2.24f),(11.82f,7,1.41f),(12.7f,9.11f,0));
            else
                brush = AnimalTail(tailFinish,trim,hare ? dark : cream,false,(0,0,0),(.7f,0,.92f),
                    (3,-.54f,.83f),(6,-.7f,.68f),(9,.28f,.6f),(11,2,.53f),(12,4,hare ? 1.53f : .43f),(12,6,0));
        }
        return new(body.Bake(),head.Bake(),brush ?? tail.Bake(),AnimalFeet(species,height,1),
            AnimalFeet(species,height,-1),eyes.Bake(),ear,neck,hip,eyeHeight,height);
    }

    private static ArrayMesh AnimalEar(Biome zone,WildlifePair species,bool round,Color cream)
    {
        using var ear = new ArmorDetails(paired:true);
        Color coat = species.Coat, trim = species.Trim;
        if (round)
        {
            ear.Disc(coat,.73f,new(-.35f,1.27f),2.48f,1);
            ear.SetSurfaceData(Bare);
            ear.Disc(trim,.81f,new(-.35f,1.27f),1.86f,.28f);
            ear.Disc(trim.Darkened(.18f),.9f,new(-.28f,.77f),1.1f,.29f);
            Tuft(ear,trim.Lightened(.47f),.95f,new(-1.41f,2.16f),new(.09f,2.59f),.34f);
        }
        else if (species.Walker==Walker.Hare)
        {
            float tip = zone==Biome.Outpost ? 9.24f : 7.56f;
            ear.Plate(zone==Biome.Hills ? coat : trim,.75f,1,new(-1.06f,-.94f),new(-1.76f,tip*.32f),
                new(-1.96f,tip*.54f),new(-1.91f,tip-1.32f),new(-1.76f,tip-.71f),new(-1.49f,tip-.31f),
                new(-1.12f,tip-.06f),new(-.83f,tip),new(-.38f,tip-.08f),new(.05f,tip-.42f),
                new(.44f,tip-1.13f),new(1.09f,tip*.61f),new(1.31f,tip*.43f),new(1.06f,-.66f));
            ear.SetSurfaceData(Bare);
            ear.Plate(zone==Biome.Hills ? trim : coat,.83f,.47f,new(-.71f,.36f),new(-1.19f,tip*.59f),
                new(-1.09f,tip-1.56f),new(-.82f,tip-1.26f),new(-.47f,tip-1.32f),
                new(-.13f,tip-1.77f),new(.49f,tip*.51f),new(.61f,.29f));
            Tuft(ear,cream,.9f,new(-.41f,.34f),new(-.74f,tip*.72f),.41f);
        }
        else
        {
            float tip = species.Walker switch { Walker.Fox => 7.44f, Walker.Ibex => 2.61f, _ => 4.08f };
            float back = species.Walker==Walker.Ibex ? -3.62f : -1.5f;
            ear.Plate(species.Walker==Walker.Panda ? cream : coat,.89f,1,new(-1.77f,-.78f),
                new(back-.74f,tip-.84f),new(back,tip),new(back+.86f,tip-.39f),new(2.31f,.22f),new(1.37f,-.61f));
            ear.SetSurfaceData(Bare);
            ear.Plate(trim,.96f,.48f,new(-1.07f,.05f),new(back+.26f,tip-1.05f),new(1.26f,.26f));
            ear.SetSurfaceData(FineCoat);
            Tuft(ear,cream,1.04f,new(.39f,-.12f),new(-.97f,tip*.47f),1.07f);
            Tuft(ear,cream,1.09f,new(-.12f,-.11f),new(-1.33f,tip*.31f),.88f);
        }
        return ear.Bake();
    }

    private ArrayMesh AnimalFeet(WildlifePair species,float height,int side)
    {
        var kind = species.Walker;
        var coat = species.Coat;
        var paw = kind==Walker.Penguin ? species.Trim : coat.Darkened(.45f);
        bool hare = kind==Walker.Hare;
        using var pair = new ArmorDetails();
        for (int end=-1;end<=1;end+=2)
        {
            if (kind==Walker.Penguin && end<0) continue;
            float z = (hare ? end : end*side)*2.3f;
            float x = 3.32f*(hare ? side : end);
            var joint = new Vector2(x,height-1.12f);
            float foot = x;
            if (kind==Walker.Crab)
            {
                foot = end*(7.21f+side*1.5f);
                var knee = new Vector2(foot,height-.61f);
                pair.Bar(coat,z+.56f,joint,knee,1.26f,1.12f);
                var ankle = new Vector2(foot*1.23f,1.37f);
                pair.Bar(coat,z+.55f,knee,ankle,1.35f,1.1f);
                pair.Plate(paw,z+.51f,1,new(ankle.X-.7f,1.58f),new(ankle.X+.7f,1.58f),new(ankle.X+end*.47f,0));
                pair.Disc(species.Trim,z+.65f,knee,.73f,1.25f);
                pair.Disc(coat,z+.72f,knee,.43f,.4f);
                pair.Disc(species.Trim,z+.62f,ankle,.51f,1.14f);
                continue;
            }
            if (kind==Walker.Penguin) foot = 0;
            else
            {
                bool haunch = hare && side<0;
                var knee = new Vector2(x+(haunch ? 1.37f : -.81f),height*.48f);
                var upper = kind==Walker.Panda ? paw : coat;
                if (z<0) upper = upper.Darkened(.16f);
                pair.SetSurfaceData(FineCoat);
                pair.Solid(_crown,new(x,height*.6f,z),new(haunch ? 5.69f : 2.71f,height*.92f,2.46f),upper,upper);
                pair.Bar(upper,z+.78f,joint,knee,1.68f,1.56f);
                pair.Bar(paw,z+.73f,knee,new(foot,.68f),1.36f,1.46f);
            }
            float length = kind==Walker.Penguin ? 5.8f : hare ? 4.62f : 3.05f;
            Color toe = kind switch
            {
                Walker.Mouse => species.Trim, Walker.Hare or Walker.Cat => new("ffe4c6"),
                Walker.Ibex => ArmorDetails.Seal, _ => paw.Lightened(.18f)
            };
            if (kind is Walker.Penguin or Walker.Mouse or Walker.Ibex) pair.SetSurfaceData(Bare);
            pair.Solid(_crown,new(foot+.04f,.73f,z),new(length-.58f,1.42f,2.34f),toe,paw);
            // Round the toes into the paw. The middle digit leads on webbed feet.
            bool split = kind==Walker.Ibex;
            for (int i=-1;i<=1;i+=split ? 2 : 1)
            {
                float lead = i==0 ? (kind is Walker.Lizard or Walker.Penguin ? .49f : .19f) : 0;
                pair.Solid(_bead,new(foot+length*.5f-.36f+lead,.54f,z+i*(split ? .46f : .72f)),
                    new(1.53f,1.07f,split ? 1.06f : .85f),toe,paw);
            }
        }
        return pair.Bake();
    }

    // Sweep a circular section perpendicular to the brush or whip. Each
    // ring can change color without any bands floating over the surface.
    private static ArrayMesh AnimalTail(AnimalSurface finish,Color coat,Color trim,bool striped,
        params (float Back,float Up,float Radius)[] path)
    {
        using var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        bool fluffy = finish==AnimalSurface.Brush;
        const int sides = 16, steps = 3;
        var rings = new Vector3[(path.Length-1)*steps+1];
        var distance = new float[rings.Length];
        Vector3 Knot(int i) => new(-path[i].Back,path[i].Up,path[i].Radius);
        Vector3 Center(int i) => new(rings[i].X,rings[i].Y,0);
        rings[0] = Knot(0);
        for (int i=1;i<rings.Length;i++)
        {
            int k = (i-1)/steps;
            rings[i] = Knot(k).CubicInterpolate(Knot(k+1),Knot(Mathf.Max(0,k-1)),
                Knot(Mathf.Min(k+2,path.Length-1)),(i-k*steps)/(float)steps);
            distance[i] = distance[i-1]+Center(i).DistanceTo(Center(i-1));
        }
        void Point(int i,int j)
        {
            if (fluffy) tool.SetUV(new(distance[i]/13,j/(float)sides));
            if (i==0 || i==rings.Length-1) { tool.AddVertex(Center(i)); return; }
            var direction = (Center(i+1)-Center(i-1)).Normalized();
            var up = new Vector3(direction.Y,-direction.X,0);
            float angle = (j%sides)*Mathf.Tau/sides;
            var section = Vector2.FromAngle(angle)*rings[i].Z;
            // Let the ends of the locks break up each colored band.
            float fringe = fluffy ? .10f*rings[i].Z*Mathf.Sin(6*angle+.47f*i) : 0;
            tool.AddVertex(Center(i)+up*section.X+Vector3.Back*section.Y+direction*fringe);
        }
        for (int i=1;i<rings.Length;i++)
        {
            int band = (i-1)/steps+1;
            var color = (striped ? band%2==0 : band>=path.Length-2) ? trim : coat;
            tool.SetColor(SurfaceMaps.WithFinish(color,FinishMap.Enamel));
            for (int j=0;j<sides;j++)
            {
                if (i>1) { Point(i-1,j); Point(i-1,j+1); Point(i,j+1); }
                if (i<rings.Length-1) { Point(i-1,j); Point(i,j+1); Point(i,j); }
            }
        }
        tool.GenerateNormals();
        if (fluffy) tool.GenerateTangents();
        tool.Index();
        return tool.Commit();
    }
}
