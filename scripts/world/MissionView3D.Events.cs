using Godot;

public partial class MissionView3D
{
    private MeshInstance3D _dome;
    private Node3D _hoops;
    private bool _signalRings;
    private readonly MeshInstance3D[] _rims = new MeshInstance3D[RideEvents.Rings.Length];
    private readonly Node3D[] _receivers = new Node3D[RideEvents.Rings.Length];

    private void RingPassed(Vector2 at) => Pulse(at,RideEvents.RingRadius+13,GameUi.Mint);
    private void WallKick() => Pulse(_world.Player.GlobalPosition,43,new("caa6ff"));
    internal void RevealSkyRail(GrindRail rail) => _feedback.RevealSkyRail(rail);

    private void SignalRing(Node3D hoop,int index,RideEvents.Move move)
    {
        // The four pickups around the active ring echo Iva's paired knocks.
        var receiver = _receivers[index] = new Node3D { Name = "Receiver" };
        hoop.AddChild(receiver);
        for (int i=0;i<4;i++)
        {
            float angle = (i/2)*Mathf.Pi+(i%2==0 ? -.22f : .22f)+Mathf.Pi/2;
            var p = new Vector3(0,RideEvents.RingRadius+6,0).Rotated(Vector3.Back,angle);
            _models.Cowl(receiver,p,new(8,5,5),new("ffb43c"),angle,profile:PlaceholderModels.Casting);
        }
        _models.Cowl(hoop,new(0,50,0),new(70,16,5),GameUi.Ink,profile:PlaceholderModels.Casting);
        hoop.AddChild(new Label3D { Name = "Step", Text = $"{index+1}  {move.ToString().ToUpperInvariant()}",
            Font = GameUi.Italic, FontSize = 44, PixelSize = .25f, Position = new(0,50,4),
            Modulate = GameUi.Cream, OutlineSize = 6, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
        // Give each move a silhouette that also reads without color or text.
        void Bar(float x,float y,float width,float angle=0)
        {
            var bar = _models.Box(hoop,new(x,y,0),new(width,3.7f,3),GameUi.Amber,angle);
            bar.MaterialOverride = _rims[index].MaterialOverride;
            bar.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        switch (move)
        {
            case RideEvents.Move.Jump:
                for (int s=-1;s<=1;s+=2) { Bar(5*s,6,15,-s*.76f); Bar(5*s,-5,15,-s*.76f); }
                break;
            case RideEvents.Move.Trick:
                for (int i=0;i<7;i++)
                {
                    float a = i*Mathf.Pi/4;
                    Bar(11*Mathf.Cos(a),11*Mathf.Sin(a),10,a+Mathf.Pi/2);
                }
                Bar(8,0,10,.65f);
                Bar(14,0,10,-.65f);
                break;
            case RideEvents.Move.Grind:
                Bar(0,5,21);
                Bar(0,-2,31);
                for (int s=-1;s<=1;s+=2) Bar(10*s,-7,10,Mathf.Pi/2);
                break;
            case RideEvents.Move.Ride:
                Bar(0,-8,31);
                Bar(0,4,22);
                for (int s=-1;s<=1;s+=2) Bar(8,4+4*s,12,s*-.8f);
                break;
        }
    }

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
            bool signal = events.Active==RideEvent.Signal;
            if (_hoops == null || _signalRings!=signal)
            {
                if (_hoops!=null) { RemoveChild(_hoops); _hoops.QueueFree(); }
                _signalRings = signal;
                _hoops = new Node3D { Name = "ParkourRings" };
                AddChild(_hoops);
                for (int index=0;index<RideEvents.Rings.Length;index++)
                {
                    var hoop = new Node3D();
                    _hoops.AddChild(hoop);
                    var tint = signal ? GameUi.Amber : new Color("61fff3");
                    var rim = _rims[index] = Ring(tint);
                    rim.Scale = Vector3.One * RideEvents.RingRadius;
                    hoop.AddChild(rim);
                    _models.Halo(hoop,tint,96,96);
                    if (signal)
                    {
                        SignalRing(hoop,index,events.Step(index));
                        continue;
                    }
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
                if (!signal) continue;
                bool next = i==events.Progress;
                var light = (StandardMaterial3D)_rims[i].MaterialOverride;
                light.AlbedoColor = next ? GameUi.Amber : GameUi.Muted;
                _receivers[i].Visible = next;
                float travel = _preferences.ReducedMotion ? 0 : Mathf.Sin(_wearTime*4)*.11f;
                _receivers[i].Rotation = Vector3.Back*travel;
            }
        }
        else _hoops?.Hide();
    }
}
