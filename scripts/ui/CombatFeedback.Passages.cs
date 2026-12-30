using Godot;

public partial class CombatFeedback
{
    private void DrawPassage(PassageTile tile, CombatLighting lights)
    {
        float strength = _settings.ReducedFlash ? .38f : 1;
        float t = tile.Travel;
        var center = Plane(_rider.Position);
        if (tile.DropsToPool || tile.Kind is Passage.Falls or Passage.Hatch)
        {
            var p = _player.Position-tile.Position;
            var basin = tile.Basin;
            if (p.X >= basin.StartX && p.X < basin.EndX && _player.Velocity.Y > 0)
            {
                float drop = Mathf.SmoothStep(tile.Lip.EndY,tile.Lip.EndY+80,p.Y)
                    * (1-Mathf.SmoothStep(basin.StartY-70,basin.StartY,p.Y));
                var tint = tile.Kind == Passage.Hatch || tile.Zone is Biome.Desert or Biome.SunDunes ? Gold :
                    tile.Surface == FlowSurface.Lava ? Ember : tile.Surface == FlowSurface.Snow ? Colors.White :
                    tile.Zone == Biome.Industrial ? new Color("59ea99") : new Color("97eaff");
                PassageStreaks(center,Vector2.Up,tint,drop*strength);
            }
        }
        switch (tile.Kind)
        {
            case Passage.Lift:
            case Passage.LiftFalls:
                if (t <= 0 || t >= 1) return;
                var car = tile.Position+tile.LiftTop;
                float drive = 4*t*(1-t);
                for (int side=-1;side<=1;side+=2)
                {
                    var roller = car+new Vector2(88*side,10);
                    var wake = tile.Occupied ? Vector2.Down : Vector2.Up;
                    lights.Offer(Point(roller),Gold,65,3.6f*drive);
                    Puff(roller,23,Fade(Gold,.57f*strength*drive));
                    if (_settings.ReducedMotion) continue;
                    Glow(roller,roller+wake*(54*drive),Vector2.Right*5,Fade(Ion,.58f*strength*drive));
                    for (int i=0;i<10;i++)
                    {
                        float age = Mathf.PosMod(_time*3.8f+i*.618f+side*.14f,1);
                        var drift = new Vector2(side*(i*7%29-11),0)+wake*(34+i*13%39);
                        var spark = roller+drift*age;
                        Filament(spark-drift*.25f,spark,1.15f,Fade(i%3==0 ? Hot : Gold,(1-age)*strength*drive));
                    }
                }
                return;
            case Passage.Portal:
            case Passage.GateFalls:
                bool leaving = t > 0;
                var floor = tile.Position+(leaving ? tile.PortalExit : tile.PortalEntry);
                var ring = Plane(PlaceholderModels.PhaseCenter(floor));
                float power = leaving ? t : 1-Mathf.SmoothStep(15,92,ring.DistanceTo(center));
                if (leaving && !_settings.ReducedMotion && tile.PhaseProgress < 1)
                {
                    var inlet = Plane(PlaceholderModels.PhaseCenter(tile.Position+tile.PortalEntry));
                    if (tile.PhaseFlight < 1) PhaseTransfer(inlet,ring,tile.PhaseFlight,strength,lights);
                    power *= Mathf.SmoothStep(.64f,.85f,tile.PhaseProgress);
                }
                if (power <= 0) return;
                lights.Offer(Point(ring),Ion,122,6*power);
                PhaseWave(ring,center,leaving,power,strength);
                return;
            case Passage.Gravity:
                if (t <= 0) return;
                float field = tile.Occupied ? Mathf.SmoothStep(0,.15f,t) : t;
                lights.Offer(Point(center),Ion,98,4.8f*field);
                // Opposing magnetic arcs turn with the board, then peel apart.
                float angle = _settings.ReducedMotion ? 0 : _player.Rotation+.4f;
                float radius = _settings.ReducedMotion ? 35 : 34+24*(1-field);
                for (int side=-1;side<=1;side+=2)
                {
                    var axis = Vector2.FromAngle(angle)*side;
                    Crescent(center,axis,radius,35,4,Fade(Ion,.86f*strength*field));
                    Crescent(center,axis,radius+5,22,1.8f,Fade(Hot,.78f*strength*field));
                }
                PassageStreaks(center,Vector2.Down,Ion,field*strength);
                return;
        }
    }

    private void PhaseTransfer(Vector2 inlet,Vector2 outlet,float u,float strength,CombatLighting lights)
    {
        // Rise inside the shaft before rounding the lip of the upper deck.
        var arc = new Vector2(-63,-65);
        var head = Bow(inlet,outlet,arc,u);
        float alpha = strength*(1-Mathf.SmoothStep(.84f,1,u));
        if (u < .32f) PhaseWave(inlet,inlet,false,1-u/.32f,strength);
        lights.Offer(Point(head),Ion,105,5*alpha);
        Puff(head,34,Fade(Ion,.82f*alpha));
        Glint(head,16,Fade(Hot,alpha),u*Mathf.Tau);
        if (u <= 0) return;
        float span = Mathf.Min(u,.38f);
        var tail = Bow(inlet,outlet,arc,u-span);
        var bend = tail.Lerp(head,.5f)+arc*(2*span*span);
        Sweep(tail,bend,head,6,Fade(Ion,alpha),0,.75f);
        Sweep(tail,bend,head,2,Fade(Hot,alpha),0,1);
        for (int s=-1;s<=1;s+=2)
            Sweep(tail,bend+new Vector2(18*s,7*s),head,1.5f,Fade(Ion,alpha),0);
    }

    private void PhaseWave(Vector2 ring, Vector2 rider, bool leaving, float power, float strength)
    {
        // Gather into the inlet and spread out of the outlet. Keep the halo
        // on the machine while the last few strands follow the moving rider.
        float alpha = power*strength;
        float radius = _settings.ReducedMotion ? 51 : Mathf.Lerp(leaving ? 90 : 68,31,power*power);
        ArcSegments(ring,radius,12,.72f,Fade(Ion,.89f*alpha),1.7f);
        if (_settings.ReducedMotion) return;
        for (int i=0;i<24;i++)
        {
            var dir = Vector2.FromAngle(i*Mathf.Tau/24+_time*.88f);
            float reach = radius+8+i*17%27;
            var head = ring+dir*(leaving ? reach : radius);
            var tail = ring+dir*(leaving ? radius : reach);
            Filament(tail,head,1.4f,Fade(i%4==0 ? Gold : Ion,alpha));
            if (i%4==0) Glint(head,5,Fade(Hot,alpha),i);
        }
        for (int side=-1;side<=1;side+=2)
        {
            var edge = ring+new Vector2(-side*26,side*12);
            var tip = rider+new Vector2(0,side*19);
            var bend = edge.Lerp(tip,.5f)+new Vector2(-18,side*24);
            Sweep(edge,bend,tip,3,Fade(Ion,alpha),.5f);
            Glint(tip,6,Fade(Hot,alpha));
        }
    }

    private void PassageStreaks(Vector2 center, Vector2 tail, Color tint, float strength)
    {
        if (_settings.ReducedMotion || strength <= 0) return;
        for (int i=0;i<18;i++)
        {
            float t = Mathf.PosMod(_time*2.7f+i*.618f,1);
            float x = (i%2==0 ? 1 : -1)*(25+i*13%42);
            var point = center+Vector2.Right*x+tail*(90-137*t);
            float alpha = strength*Mathf.Sin(t*Mathf.Pi);
            Filament(point+tail*(16+i*7%32),point,1.1f,Fade(tint,alpha));
        }
    }
}
