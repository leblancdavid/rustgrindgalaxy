using Godot;

// Reuse four shadowless lights. The scene effects own their lifetimes, so pausing
// or removing an effect never leaves a separate timer running for its light.
internal sealed class CombatLighting
{
    private readonly record struct Source(Vector3 Center, Color Tint, float Radius, float Energy, float Priority);
    private readonly Source[] _sources = new Source[4];
    private readonly OmniLight3D[] _lights = new OmniLight3D[4];
    private readonly Viewport _viewport;
    private int _count;
    internal Vector3 Rider { private get; set; }

    internal CombatLighting(Node3D view)
    {
        _viewport = view.GetViewport();
        var rig = new Node3D { Name = "CombatLighting" };
        view.AddChild(rig);
        for (int i=0;i<_lights.Length;i++)
        {
            _lights[i] = new OmniLight3D { Name = $"Burst{i}", Visible = false,
                OmniAttenuation = .28f, LightSpecular = .32f, ShadowEnabled = false };
            rig.AddChild(_lights[i]);
        }
    }

    internal void Offer(Vector3 center, Color tint, float radius, float energy)
    {
        if (energy < .04f) return;
        // Work in projected mission units. Fade near the edges so off-camera
        // chain kills cannot spend the light budget or dim nearby attacks.
        var camera = _viewport.GetCamera3D();
        if (camera == null) return;
        var screen = _viewport.GetVisibleRect();
        if (screen.Size.Y <= 0) return;
        var offset = (camera.UnprojectPosition(center)-screen.GetCenter()).Abs();
        var outside = (offset-screen.Size*.5f).Max(Vector2.Zero);
        float units = camera.Size/screen.Size.Y;
        energy *= 1-Mathf.SmoothStep(0,radius,outside.Length()*units);
        energy *= 1-.56f*Mathf.SmoothStep(140,430,offset.Length()*units);
        if (energy < .04f) return;
        float priority = energy*(2-Mathf.SmoothStep(60,180,center.DistanceTo(Rider)));
        var candidate = new Source(center,tint,radius,energy,priority);
        int weakest = 0;
        for (int i=0;i<_count;i++)
        {
            // Nearby shots and chain kills share one pool of light.
            if (center.DistanceSquaredTo(_sources[i].Center) < 48*48)
            {
                if (energy > _sources[i].Energy) _sources[i] = candidate;
                return;
            }
            if (_sources[i].Priority < _sources[weakest].Priority) weakest = i;
        }
        if (_count < _sources.Length) weakest = _count++;
        else if (priority <= _sources[weakest].Priority) return;
        _sources[weakest] = candidate;
    }

    internal void Present(bool reducedFlash)
    {
        float total = 0;
        for (int i=0;i<_count;i++) total += _sources[i].Energy;
        float scale = 18/Mathf.Max(18,total);
        for (int i=0;i<_lights.Length;i++)
        {
            var light = _lights[i];
            light.Visible = i < _count && !reducedFlash;
            if (!light.Visible) continue;
            var source = _sources[i];
            light.Position = source.Center+new Vector3(0,6,23);
            light.LightColor = source.Tint;
            light.LightEnergy = source.Energy*scale;
            light.OmniRange = source.Radius;
        }
        _count = 0;
    }
}
