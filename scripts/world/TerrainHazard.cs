using Godot;

// One trigger per site. The warning locks the approach speed and direction:
// braking after the rumble lets the wave pass without tracking the rider.
internal sealed class TerrainHazard(Passage kind,float site)
{
    internal static float[] Sites(int variant) => variant switch
    {
        1 => [390,910], 2 => [270,640,1010], _ => [640]
    };
    internal readonly float Site = site;
    internal bool Roots => kind==Passage.Roots;
    internal bool Snow => kind==Passage.Avalanche;
    internal float Radius => Roots ? 26 : Snow ? 43 : 32;
    internal float Height => Roots ? 68 : Snow ? 46 : 51;
    internal float Direction { get; private set; } = 1;
    internal float X => Site+(Roots ? 0 : (0.5f-Sweep)*(Snow ? 254 : 192)*Direction);
    internal float Warning => _elapsed<0 ? 0 : Mathf.Min(1,_elapsed/_delay);
    internal float Sweep => Mathf.Clamp((_elapsed-_delay)/Duration,0,1);
    internal float Rise => Mathf.SmoothStep(0,Roots ? .16f : .09f,Sweep)*(1-Mathf.SmoothStep(.76f,1,Sweep));
    private float Duration => Roots ? 1.34f : Snow ? 1.09f : .91f;
    private float _elapsed = -1, _delay;
    private bool _spent, _clear = true;

    internal void Approach(World world,float x,float clearance)
    {
        float distance = Mathf.Abs(x-Site);
        if (distance>256) _clear = true;
        if (_elapsed<0)
        {
            if (distance>256 || !_clear) return;
            _clear = false;
            Direction = x<Site ? 1 : -1;
            float approach = distance/Mathf.Clamp(Mathf.Abs(world.Player.Velocity.X),180,460);
            _delay = Mathf.Max(.42f,approach-(Roots ? .34f : Duration*.5f));
            _elapsed = 0;
            world.Sounds.Play(Roots ? GameAudio.Cue.Creak : GameAudio.Cue.Crack,-1,.72f);
        }
        if (_spent || Rise<.1f || Mathf.Abs(x-X)>Radius+7 || clearance>Height*Rise) return;
        _spent = true;
        world.Player.ReceiveHit(1,null,hazard:true);
    }

    internal void Step(float dt)
    {
        if (_elapsed<0) return;
        _elapsed += dt;
        if (_elapsed<_delay+Duration) return;
        _elapsed = -1;
        _spent = false;
    }
}
