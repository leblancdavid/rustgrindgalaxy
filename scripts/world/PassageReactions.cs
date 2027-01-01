using Godot;

public sealed partial class PlaceholderModels
{
    private ArrayMesh[] _goldFish, _blueFish;

    private void ReefSchool(Node3D root,Vector3 vent)
    {
        // Use the same forked tails, fins and gill bars as the passing school.
        _goldFish ??= Wildlife(Biome.Underwater,new("ffad39"),new("ffde79"));
        _blueFish ??= Wildlife(Biome.Underwater,new("28bac6"),new("78efdf"));
        for (int i=0;i<6;i++)
        {
            int side = i%2==0 ? -1 : 1;
            float seed = vent.X*.08f+i*2.4f;
            var origin = vent+new Vector3(side*(62+14*i),46+21*i,-7*i);
            var dart = new Node3D { Name = "ReefFish", Scale = Vector3.One*(1.88f+.14f*(i%3)) };
            root.AddChild(dart);
            var tail = FishParts(dart,i%3==0 ? _goldFish : _blueFish);
            _passageMotion.Add(time =>
            {
                float t = time*2.3f+seed;
                var offset = root.Position+origin-_fieldRider;
                float flee = 1-Mathf.SmoothStep(60,218,offset.Length());
                dart.Position = origin+new Vector3(16*Mathf.Sin(t)+side*76*flee,7*Mathf.Sin(t*1.3f)+44*flee,-26*flee);
                dart.Rotation = new(0,(side<0 ? Mathf.Pi : 0)+(.12f+.27f*flee)*Mathf.Sin(5*t),.09f*Mathf.Cos(t)+.4f*flee);
                tail.Rotation = new(0,(.54f+.39f*flee)*Mathf.Sin(5*t-.8f),.11f*Mathf.Cos(t*3));
            });
        }
    }

    private void LavaCracks(Node3D root,Vector3 vent)
    {
        var seams = new Scenery();
        // Each fork follows the deck in XZ. Keep a dark crust outside the
        // glowing seam, with less exposed lava as it leaves the vent.
        void Fissure(Vector2 a,Vector2 b,float width)
        {
            var mid = (a+b)*.5f;
            float yaw = -(b-a).Angle(), length = a.DistanceTo(b)+width*.72f;
            seams.Part(new(mid.X,0,mid.Y),new(length,1,width*2.1f),new("52242a"),finish:FinishMap.Basalt,yaw:yaw);
            seams.Part(new(mid.X,.39f,mid.Y),new(length,.52f,width),new("ff631b"),yaw:yaw,lit:true);
            if (width>1.65f)
                seams.Part(new(mid.X,.6f,mid.Y),new(length,.44f,width*.43f),Gold,yaw:yaw,lit:true);
        }
        for (int side=-1;side<=1;side+=2)
        {
            var start = new Vector2(side*55,2);
            for (int j=0;j<9;j++)
            {
                float shift = Mathf.Sin(j*2.85f+side);
                var end = new Vector2(side*(65+11*j),3+shift*8);
                Fissure(start,end,3.1f-.27f*j);
                if (j%3==1) Fissure(end,end+new Vector2(side*6,shift>0 ? 8 : -10),1.42f);
                start = end;
            }
        }
        var lava = seams.Attach(root,Casting,"LavaFractures");
        _passageMotion.Add(_ =>
        {
            float heat = _weather.SteadyLights ? .6f :
                1-Mathf.SmoothStep(72,276,(root.Position+vent-_fieldRider).Length());
            lava.Position = vent-Vector3.Up*.71f;
            lava.Scale = new(.53f+.47f*heat,1+heat*.49f,1);
            lava.Transparency = .74f*(1-heat);
        });
    }

    private void SplitSoil(Node3D root,Vector3 foot,TerrainHazard hazard,Color soil)
    {
        foreach (int side in new[] {-1,1})
        {
            var bank = new Scenery();
            for (int i=0;i<7;i++)
            {
                var p = new Vector3(side*(4+i*5),-4,-9+7*(i%3));
                bank.Rocks.Part(p,new(16,12,14),soil.Lightened(.12f),i);
                bank.Leaves.Part(p+Vector3.Up*5,new(6,15,7),new("8aaf39"),side*i*.49f);
            }
            var sod = bank.Attach(root,Casting,"HeavingSoil");
            _passageMotion.Add(_ =>
            {
                float push = _weather.ReducedMotion ? 0 : hazard.Warning*(1-Mathf.SmoothStep(.45f,1,hazard.Sweep));
                float kick = push*Mathf.Sin(Mathf.Pi*Mathf.Min(1,hazard.Sweep*2.6f));
                sod.Position = foot+new Vector3(side*(push*12+18*kick),7*push+18*kick,0);
                sod.Rotation = new(0,0,-side*(.22f*push+.52f*kick));
            });
        }
    }

    private void LooseBank(Node3D root,Vector3 foot,TerrainHazard hazard,Color shell,Color crown)
    {
        // Lead the damaging front with a smaller slide farther up the slope.
        // Use the same locked warning clock in either direction of travel.
        var fault = new Scenery();
        for (int j=0;j<10;j++)
        {
            float wiggle = Mathf.Sin(j*2.4f);
            fault.Part(new(wiggle*4,j*11,0),new(3,16,3),hazard.Snow ? Ice : new Color("ff9b52"),wiggle*.65f,lit:true);
        }
        var crack = fault.Attach(root,Casting,"CliffCrack");
        _passageMotion.Add(_ =>
        {
            float w = hazard.Warning;
            crack.Visible = w>0 && hazard.Sweep<.25f;
            crack.Position = foot+new Vector3(hazard.Direction*166,22,-68);
            crack.Scale = new(1,Mathf.Max(.03f,w),1);
        });
        for (int i=0;i<4;i++)
        {
            float delay = .08f*i;
            var chunks = new Scenery();
            for (int j=0;j<12;j++)
            {
                float w = hazard.Snow ? 14+6*Mathf.Sin(j) : 4+j%6;
                var p = new Vector3(7*(j%4)-12,8*Mathf.Sin(j*3+i),4*j);
                chunks.Rocks.Part(p,new(w*1.6f,w,w),j%2==0 ? shell : crown,j,yaw:i);
            }
            var drift = chunks.Attach(root,Casting,hazard.Snow ? "PowderCascade" : "LooseShale");
            _passageMotion.Add(_ =>
            {
                float progress = Mathf.Clamp((hazard.Warning+hazard.Sweep-delay)/.86f,0,1);
                drift.Visible = !_weather.ReducedMotion && progress is >0 and <1;
                if (!drift.Visible) return;
                float fall = progress*progress;
                float size = Mathf.Sin(Mathf.Pi*progress);
                drift.Position = foot+new Vector3(hazard.Direction*(184-76*fall),164-158*fall,-159+81*fall);
                drift.Rotation = new(progress*1.4f,delay*5,hazard.Direction*(hazard.Snow ? progress : 5*progress));
                drift.Scale = Vector3.One*Mathf.Max(.01f,size);
            });
        }
    }
}
