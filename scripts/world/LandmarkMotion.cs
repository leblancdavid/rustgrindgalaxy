using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly record struct Machine(Node3D Mount, float X, float Speed, Form Kind, float Phase);
    private readonly List<Machine> _machines = new();
    private float _lastLandscapeTime, _machineTime, _bladeAngle;

    // Moving parts share their frame's parallax parent and scale. Each assembly
    // uses one batch, with all its pieces authored relative to the bearing.
    private void Landmark(Node3D layer, Scenery frame, Form kind, Vector3 foot, float scale, Color body, Color accent)
    {
        if (kind is not (Form.Windmill or Form.Derrick or Form.Dock))
        {
            frame.Draw(kind,foot,scale,body,accent);
            return;
        }
        var parts = new Scenery();
        var lights = new Scenery();
        var dark = body.Darkened(.32f);
        var edge = accent.Lerp(Ice,.17f);
        if (layer==_ridge)
        {
            // Raise the bearing above adjacent trees and service tanks. Extend the
            // foundation into the original terrace without moving the terrain.
            float rise = kind==Form.Dock ? 25 : 44;
            frame.Part(foot+Vector3.Up*rise*.5f,new(11*scale,rise+5,13*scale),dark);
            for (int s=-1;s<=1;s+=2)
                frame.Part(foot+new Vector3(s*9,rise*.45f,0),new(4,rise,8),body,s*.34f);
            foot += Vector3.Up*rise;
            frame.Part(foot,new(29*scale,6,22*scale),dark);
            frame.Part(foot+Vector3.Up*3,new(24*scale,2,23*scale),accent);
        }
        frame.Draw(kind,foot,scale,body,accent);
        Vector3 pivot;
        string name;
        if (kind == Form.Windmill)
        {
            name = "Turbine";
            pivot = new(0,66,13);
            for (int i=0;i<3;i++)
            {
                float a = i*Mathf.Tau/3;
                var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
                parts.Part(axis*7,new(3,14,4),dark,a);
                parts.Part(axis*18,new(6,20,3),accent,a);
                parts.Part(axis*31,new(4,12,3),edge,a);
                parts.Part(axis*36,new(4,3,4),dark,a);
                lights.Lamp(axis*35+Vector3.Back*2.5f,2.5f,1.5f,new("ffc18c"),a);
            }
        }
        else if (kind == Form.Dock)
        {
            name = "DockRing";
            pivot = new(0,65,11);
            for (int i=0;i<12;i++)
            {
                float a = i*Mathf.Tau/12;
                var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
                parts.Part(axis*31,new(18,6,7),body,a);
                if (i%3==0)
                {
                    parts.Part(axis*16,new(3,29,4),dark,a);
                    parts.Part(axis*31,new(11,10,9),dark,a);
                    parts.Part(axis*31+Vector3.Back*5,new(8,3,2),edge,a);
                    lights.Lamp(axis*31+Vector3.Back*6.5f,7,1.5f,new("b1b0ff"),a);
                }
                else parts.Part(axis*31+Vector3.Back*4,new(12,1,2),accent,a);
            }
        }
        else
        {
            name = "Hoist";
            pivot = new(56,81,0);
            for (int s=-1;s<=1;s+=2)
            {
                parts.Part(new(s*2,-11,0),new(1.3f,23,2),dark);
                parts.Part(new(s*5,-25,0),new(1.5f,13,2),dark,s*.87f);
                parts.Part(new(s*11,-35,0),new(3,14,17),body);
                lights.Lamp(new(s*10,-31,9),2,2,new("ffb26d"));
            }
            parts.Part(new(0,-21,0),new(7,5,5),accent);
            parts.Part(new(0,-35,0),new(24,12,15),accent);
            for (int i=-1;i<=1;i++) parts.Part(new(6*i,-35,8),new(3,11,2),dark,-.3f);
        }
        var mount = parts.Attach(layer,_armor ??= ArmorMesh(),name);
        if (layer!=_foreground) AttachLights(lights,mount);
        mount.SetMeta("mechanism",name);
        mount.Position = foot+pivot*scale;
        mount.Scale = Vector3.One*scale;
        float phase = Mathf.PosMod(foot.X*.019f+foot.Y*.013f,Mathf.Tau);
        float speed = layer==_ridge ? RidgeSpeed : layer==_foreground ? FringeSpeed : 1;
        _machines.Add(new(mount,mount.Position.X,speed,kind,phase));
        mount.Rotation = Vector3.Back*Angle(kind,phase);
    }

    private float Angle(Form kind,float phase) => kind switch
    {
        Form.Windmill => phase-_bladeAngle,
        Form.Dock => phase+_machineTime*.19f,
        _ => .087f*Mathf.Sin(phase+_machineTime*1.14f)
    };

    private void MoveLandmarks(Vector3 focus,float time,float wind)
    {
        float dt = time-_lastLandscapeTime;
        _lastLandscapeTime = time;
        if (_weather.ReducedMotion)
        {
            _foliage.SetShaderParameter("breeze",Vector2.Zero);
            return;
        }
        _machineTime += dt;
        _foliage.SetShaderParameter("breeze",new Vector2(_machineTime,Mathf.Clamp(wind/65,.14f,1)));
        _bladeAngle += dt*(.42f+Mathf.Min(1.4f,Mathf.Abs(wind)*.015f));
        foreach (var machine in _machines)
        {
            if (Mathf.Abs(machine.X-focus.X*machine.Speed)>850) continue;
            machine.Mount.Rotation = Vector3.Back*Angle(machine.Kind,machine.Phase);
        }
    }
}
