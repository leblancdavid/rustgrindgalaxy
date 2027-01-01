using Godot;

// Decorative movement follows the existing attack timers, including interruptions.
internal partial class WardenRig : OrdnanceRig
{
    private readonly Node3D[] _arms = { new(), new() };
    internal readonly Node3D Mantle = new() { Name = "Mantle" };
    internal MeshInstance3D PressureGauge;
    internal readonly Node3D[] Gears = { new() { Name = "LeftDrive" }, new() { Name = "RightDrive" } };
    internal readonly Node3D[] Fins = { new() { Name = "LeftFin" }, new() { Name = "RightFin" } };
    internal readonly MeshInstance3D[] Covers = new MeshInstance3D[2];
    private readonly Transform3D[] _released = new Transform3D[2];
    private float _deploy, _final, _spin, _entrance;
    private float _open, _press;

    internal Node3D Arm(int side) => _arms[side<0 ? 0 : 1];

    internal void Mount()
    {
        foreach (var arm in _arms) AddChild(arm);
        foreach (var gear in Gears) AddChild(gear);
        for (int i=0;i<2;i++) _arms[i].AddChild(Fins[i]);
        AddChild(Mantle);
    }

    private void TransformShell(CombatDroneEnemy boss,float dt,float pulse,bool reduced)
    {
        if (boss.ShowArena) _entrance = Mathf.Min(1,_entrance+dt*1.5f);
        if (boss.Enraged)
        {
            if (_deploy==0)
                for (int i=0;i<2;i++)
                {
                    var shell = Covers[i];
                    _released[i] = shell.GlobalTransform;
                    shell.TopLevel = true;
                    shell.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                }
            _deploy = reduced ? 1 : Mathf.Min(1,_deploy+dt*1.54f);
            for (int i=0;i<2;i++)
            {
                var shell = Covers[i];
                if (!shell.Visible) continue;
                if (_deploy>=1) { shell.Hide(); continue; }
                float x = i*2-1;
                var motion = new Vector3(x*94,83+i*29,28)*_deploy+Vector3.Down*(178*_deploy*_deploy);
                shell.Transform = new(_released[i].Basis.Rotated(new Vector3(.25f,.5f,x).Normalized(),_deploy*5),
                    _released[i].Origin+motion);
                shell.Transparency = Mathf.SmoothStep(.51f,1,_deploy);
            }
        }
        if (boss.FinalPhase)
            _final = reduced ? 1 : Mathf.Min(1,_final+dt*1.28f);
        float open = Mathf.SmoothStep(0,.86f,_deploy);
        if (!reduced) _spin += dt*(.48f+open*.89f+.61f*_open);
        for (int i=0;i<2;i++)
        {
            int side = 2*i-1;
            Gears[i].Rotation = Vector3.Back*(_spin*side*3);
            var fin = Fins[i];
            switch (boss.Sector)
            {
                case 0: fin.Position = new(0,open*5+_press*3,0); break;
                case 1: fin.Rotation = Vector3.Back*(side*(.30f*open+.34f*_open+.09f*pulse)); break;
                case 2:
                    // Let the caps breathe behind the sight glasses.
                    float span = 1+.23f*open+.11f*pulse*side;
                    fin.Scale = new(span,span,1);
                    break;
                case 3: fin.Rotation = Vector3.Back*(side*(.48f*open+.26f*_open)); break;
                case 4: fin.Rotation = Vector3.Back*(-1.4f*_spin); break;
                // The inner feathers counter the wing's lift, then spread
                // out beside the rising diadem instead of crossing its face.
                case 5: fin.Rotation = Vector3.Back*(side*(-.12f*open+.31f*_final-.31f*_open+.043f*pulse)); break;
            }
        }
        switch (boss.Sector)
        {
            case 0:
                Mantle.Position = Vector3.Up*(open*4+_press*3);
                // Track the physical stroke on the Keeper's scale. Park the
                // pointer when ambient movement is disabled.
                float angle = reduced ? 2.67f : 2.67f-3.24f*_press;
                PressureGauge.SetInstanceShaderParameter("dial_axis",Vector2.FromAngle(angle));
                break;
            case 1: Mantle.Scale = new(1+open*.21f,1+open*.16f,1); break;
            case 2: Mantle.Scale = Vector3.One*(1+.066f*pulse+.17f*open); break;
            case 3: case 4:
                Mantle.Rotation = Vector3.Back*(_spin*(boss.Sector==3 ? .69f : -1));
                Mantle.Scale = Vector3.One*(1+.16f*open+.031f*pulse);
                break;
            case 5:
                Mantle.Position = Vector3.Up*(4*open+7*_final);
                Mantle.Scale = new(1+.24f*_final,1+.37f*_final,1);
                break;
        }
    }

    internal void Animate(CombatDroneEnemy boss, float time, float dt, bool reduced)
    {
        float load = boss.Engaged && boss.BurstWarning ? 1 : 0;
        _open = Mathf.Lerp(_open,load,1-Mathf.Exp(-10*dt));
        float stroke = boss.PressWarning ? Mathf.SmoothStep(0,1,boss.PressProgress) : 0;
        _press = Mathf.Lerp(_press,stroke,1-Mathf.Exp(-24*dt));
        float pulse = reduced ? 0 : Mathf.Sin(time*(boss.Enraged ? 4.6f : 3)+boss.MotionPhase);
        TransformShell(boss,dt,pulse,reduced);
        float unveil = reduced ? 0 : 1-Mathf.SmoothStep(0,1,_entrance);
        float opened = Mathf.SmoothStep(.1f,.81f,_deploy);
        float travel = _open*(boss.Enraged ? 1 : .76f)*(reduced ? .4f : 1);
        for (int s=-1;s<=1;s+=2)
        {
            Vector3 pivot = default, shift = default;
            float turn = 0;
            switch (boss.Sector)
            {
                case 0:
                    shift.Y = -_press*(reduced ? 3 : 10+6*opened);
                    break;
                case 1:
                    pivot = new(s*17,4,0);
                    turn = s*(.28f*travel+.08f*pulse+.22f*opened);
                    break;
                case 2:
                    shift = new(s*travel*2.5f,s*pulse*1.4f,0);
                    break;
                case 3:
                    pivot = new(s*19,-5,0);
                    turn = -s*travel*.38f;
                    break;
                case 4:
                    turn = travel*.74f+pulse*.12f+_spin*.39f;
                    shift.X = s*2*travel;
                    break;
                case 5:
                    pivot = new(s*17,2,0);
                    turn = s*(travel*.48f+.035f*pulse+.33f*opened-.89f*_final);
                    break;
            }
            if (!reduced)
            {
                float drag = Mathf.Clamp(boss.Velocity.X/130,-1,1);
                float lift = Mathf.Clamp(-boss.Velocity.Y/92,-1,1);
                float recovery = Kick[s<0 ? 0 : 1];
                shift += new Vector3(-1.35f*drag,.69f*pulse-1.4f*lift+recovery*2,0)*(1-_press);
                turn += (.09f*drag+s*(.06f*lift-.16f*recovery))*(1-_press);
            }
            if (boss.Sector!=4) shift.X += s*(opened*3+4*_final-5*unveil);
            var rotation = new Basis(Vector3.Back,turn-s*.23f*unveil);
            Arm(s).Transform = new(rotation,pivot-rotation*pivot+shift);
        }
    }
}
