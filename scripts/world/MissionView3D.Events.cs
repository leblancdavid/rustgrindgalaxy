using Godot;

public partial class MissionView3D
{
    private MeshInstance3D _dome;
    private Node3D _hoops;

    private void UpdateEventModels()
    {
        var events = _world.Events;
        if (events.Locked)
        {
            if (_dome == null)
            {
                _dome = new MeshInstance3D
                {
                    Name = "LockdownDome",
                    Mesh = new SphereMesh { IsHemisphere = true, Height = 1, Radius = 1, Rings = 48, RadialSegments = 128 },
                    Scale = new(RideEvents.Radius, RideEvents.Height, 148),
                    MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Lockdown.gdshader") },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                };
                AddChild(_dome);
            }
            _dome.Show();
            _dome.Position = Point(events.DomeCenter);
            _dome.SetInstanceShaderParameter("clock", _preferences.ReducedMotion ? 0f : _wearTime);
            _dome.SetInstanceShaderParameter("dim", _preferences.ReducedFlash);
            for (int side = -1; side <= 1; side += 2)
                _combatLights.Offer(_dome.Position + new Vector3(side*RideEvents.Radius,15,0), new("ff4356"), 105, 5);
        }
        else _dome?.Hide();

        if (events.Active is RideEvent.Parkour or RideEvent.Signal)
        {
            if (_hoops == null)
            {
                _hoops = new Node3D { Name = "ParkourRings" };
                AddChild(_hoops);
                for (int index=0;index<RideEvents.Rings.Length;index++)
                {
                    var hoop = new Node3D();
                    _hoops.AddChild(hoop);
                    var rim = Ring(new("61fff3"));
                    rim.Scale = Vector3.One * RideEvents.RingRadius;
                    hoop.AddChild(rim);
                    _models.Halo(hoop,new("29ece4"),96,96);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i*Mathf.Pi/2;
                        var mark = new Vector3(0,RideEvents.RingRadius+1,0).Rotated(Vector3.Back,a);
                        _models.Cowl(hoop,mark,new(15,6,5),new("172337"),a,FinishMap.Radiator,PlaceholderModels.Casting);
                        _models.Cowl(hoop,mark+Vector3.Back*3,new(10,2,2),new("ffb43c"),a,profile:PlaceholderModels.Casting);
                    }
                    for (int side = -1; side <= 1; side += 2)
                        _models.Cowl(hoop,new(0,side*5,0),new(4,15,3),new("ffb43c"),side*.72f,profile:PlaceholderModels.Casting);
                }
            }
            _hoops.Show();
            _hoops.Position = Point(events.Origin);
            for (int i = 0; i < RideEvents.Rings.Length; i++)
            {
                var hoop = _hoops.GetChild<Node3D>(i);
                hoop.Visible = i<events.Hoops.Length && !events.RingHit(i);
                if (!hoop.Visible) continue;
                hoop.Position = Point(events.Hoops[i],-8);
            }
        }
        else _hoops?.Hide();
    }
}
