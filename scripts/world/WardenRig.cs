using Godot;

// Decorative movement follows the existing attack timers, including interruptions.
internal partial class WardenRig : OrdnanceRig
{
    private readonly Node3D[] _arms = { new(), new() };
    private float _open, _press;

    internal Node3D Arm(int side) => _arms[side<0 ? 0 : 1];

    internal void Mount()
    {
        foreach (var arm in _arms) AddChild(arm);
    }

    internal void Animate(CombatDroneEnemy boss, float time, float dt, bool reduced)
    {
        float load = boss.Engaged && boss.BurstWarning ? 1 : 0;
        _open = Mathf.Lerp(_open,load,1-Mathf.Exp(-10*dt));
        float stroke = boss.PressWarning ? Mathf.SmoothStep(0,1,boss.PressProgress) : 0;
        _press = Mathf.Lerp(_press,stroke,1-Mathf.Exp(-24*dt));
        float pulse = reduced ? 0 : Mathf.Sin(time*3);
        float travel = _open*(boss.Enraged ? 1 : .76f)*(reduced ? .4f : 1);
        for (int s=-1;s<=1;s+=2)
        {
            Vector3 pivot = default, shift = default;
            float turn = 0;
            switch (boss.Sector)
            {
                case 0:
                    shift.Y = -_press*(reduced ? 3 : 10);
                    break;
                case 1:
                    pivot = new(s*17,4,0);
                    turn = s*(.28f*travel+.04f*pulse);
                    break;
                case 2:
                    shift = new(s*travel*2.5f,s*pulse*1.4f,0);
                    break;
                case 3:
                    pivot = new(s*19,-5,0);
                    turn = -s*travel*.38f;
                    break;
                case 4:
                    turn = travel*.74f+pulse*.12f;
                    shift.X = s*2*travel;
                    break;
                case 5:
                    pivot = new(s*17,2,0);
                    turn = s*(travel*.48f+.035f*pulse);
                    break;
            }
            var rotation = new Basis(Vector3.Back,turn);
            Arm(s).Transform = new(rotation,pivot-rotation*pivot+shift);
        }
    }
}
