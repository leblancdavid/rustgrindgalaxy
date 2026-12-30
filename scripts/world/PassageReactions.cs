using Godot;

public sealed partial class PlaceholderModels
{
    private void ReefSchool(Node3D root,Vector3 vent)
    {
        for (int i=0;i<6;i++)
        {
            int side = i%2==0 ? -1 : 1;
            float seed = vent.X*.08f+i*2.4f;
            var origin = vent+new Vector3(side*(62+14*i),46+21*i,-7*i);
            var fish = new Scenery();
            var color = i%3==0 ? new Color("ffad39") : new Color("44d7d8");
            fish.Leaves.Part(default,new(11,24,7),color,Mathf.Pi*.5f);
            fish.Leaves.Part(new(1,-2,3),new(5,15,4),Ice,Mathf.Pi*.5f);
            fish.Shards.Part(new(-12,0,0),new(12,10,4),color,-Mathf.Pi*.5f);
            fish.Part(new(6,1,3),new(2,2,2),Ink);
            var dart = fish.Attach(root,Casting,"ReefFish");
            _passageMotion.Add(time =>
            {
                float t = time*2.3f+seed;
                var offset = root.Position+origin-_fieldRider;
                float flee = 1-Mathf.SmoothStep(60,218,offset.Length());
                dart.Position = origin+new Vector3(16*Mathf.Sin(t)+side*76*flee,7*Mathf.Sin(t*1.3f)+44*flee,-26*flee);
                dart.Rotation = new(0,(side<0 ? Mathf.Pi : 0)+(.12f+.27f*flee)*Mathf.Sin(5*t),side*(.09f*Mathf.Cos(t)+.4f*flee));
            });
        }
    }

    private void LavaCracks(Node3D root,Vector3 vent)
    {
        var seams = new Scenery();
        for (int side=-1;side<=1;side+=2)
        for (int j=0;j<9;j++)
        {
            float shift = Mathf.Sin(j*2.85f+side);
            var p = new Vector3(side*(65+11*j),0,6+shift*6);
            seams.Part(p,new(16,2,4),new("ff7118"),yaw:shift*.72f,lit:true);
            if (j%2==0) seams.Part(p+Vector3.Back*6,new(19,1.7f,2),Gold,yaw:side*.92f,lit:true);
        }
        var lava = seams.Attach(root,Casting,"LavaFractures");
        _passageMotion.Add(_ =>
        {
            float heat = _weather.ReducedMotion || _weather.SteadyLights ? .6f :
                1-Mathf.SmoothStep(72,276,(root.Position+vent-_fieldRider).Length());
            lava.Position = vent;
            lava.Scale = new(.53f+.47f*heat,1+heat*2,1);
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
