using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class TrickModule
{
    // Icons, item descriptions and the inspector read the same signed turns.
    internal static IEnumerable<(string Axis,string Motion,int Turns)> Axes(Form form)
    {
        if (form.X != 0) yield return ("X","roll",form.X);
        if (form.Y != 0) yield return ("Y","spin",form.Y);
        if (form.Z != 0) yield return ("Z","pitch",form.Z);
    }

    internal string MotionLabel(ModuleType type)
    {
        var form = Technique(type);
        if (type == ModuleType.Flip)
            return string.Join("  ·  ",Axes(form).Select(a =>
                $"{a.Axis} {a.Motion} {a.Turns*180:0;−0}°"));
        if (type == ModuleType.Grind)
        {
            var rail = form.Grind;
            string contact = rail.Pivot switch { > 0 => "Nose", < 0 => "Tail", _ => "Center" };
            string entry = rail.QuarterTurns switch
            {
                4 => "Full flip",
                2 => "Inverted",
                1 => "On edge",
                _ when rail.Yaw != 0 => $"Turn {rail.Yaw*180/MathF.PI:0;−0}°",
                _ => rail.Pitch switch { > 0 => "Nose up", < 0 => "Nose down", _ => "Level" }
            };
            return $"{contact} on rail · {entry}";
        }
        if (type != ModuleType.Grab) return "";
        var grip = form.Grip;
        string hand = grip.OtherX.HasValue ? "Both hands" : grip.Hand == 0 ? "Rear hand" : "Lead hand";
        string edge = grip.X switch { >= 14 => "nose", <= -14 => "tail", _ => grip.Z > 0 ? "near edge" : "far edge" };
        if (grip.OtherX is float x)
        {
            if (Math.Abs(grip.X-x) > 30) edge = "both ends";
            else if (Math.Abs(grip.X) < 14 && grip.Z*grip.OtherZ < 0) edge = "opposite edges";
        }
        return $"{hand} · {edge}";
    }

    // Array positions are save IDs. Append new forms after the original 6/4/4.
    // Turns are signed half turns; the upper body counters the board's swing.
    internal readonly record struct FlipPose(float Reach, float Twist, float Tuck, float Sweep, int Beats = 1);
    private static Form Flip(string name,float seconds,float difficulty,int x,int y,int z,FlipPose pose)
        => new Form(name,seconds,difficulty,x,y,z) { Flip = pose };

    private static readonly Form[] Flips =
    {
        Flip("Kickflip",          .50f,1,      2, 0,0, new(.85f, .11f,.68f, .44f)),
        Flip("Double flip",       .68f,1.04f,  4, 0,0, new(.62f,-.14f,1.12f,.58f,2)),
        Flip("Varial",            .58f,1.05f,  2, 2,0, new(.97f, .29f,.64f, .81f)),
        Flip("Corkscrew",         .78f,1.09f,  4, 2,2, new(.66f,-.33f,1.27f,.94f,2)),
        Flip("Shove-it",          .34f,.97f,   0, 1,0, new(1.22f,.18f,.29f,-.66f)),
        Flip("Barrel roll",       .55f,1,      0, 0,2, new(.74f,-.26f,.82f,-.89f)),
        Flip("Heelflip",          .49f,1,     -2, 0,0, new(1.06f,-.16f,.48f,-.45f)),
        Flip("Double heelflip",   .67f,1.04f, -4, 0,0, new(.89f, .15f,.81f,-.52f,2)),
        Flip("Triple kickflip",   .76f,1.08f,  6, 0,0, new(.72f, .09f,1.16f,.39f,3)),
        Flip("Triple heelflip",   .77f,1.09f, -6, 0,0, new(1.1f,-.12f,.91f,-.47f,3)),
        Flip("Frontside shove-it",.36f,.98f,   0,-1,0, new(1.32f,-.19f,.37f,.56f)),
        Flip("360 shove-it",      .48f,1.01f,  0, 2,0, new(1.28f,.27f,.48f,-.85f)),
        Flip("Frontside 360 shove",.51f,1.02f, 0,-2,0, new(1.14f,-.31f,.55f,.78f)),
        Flip("540 shove-it",      .63f,1.06f,  0, 3,0, new(1.04f,.26f,.65f,-.71f,2)),
        Flip("Varial kickflip",   .52f,1.02f,  2, 1,0, new(.92f, .22f,.75f, .58f)),
        Flip("Varial heelflip",   .54f,1.03f, -2,-1,0, new(1.13f,-.24f,.69f,-.62f)),
        Flip("Hardflip",          .56f,1.04f,  2,-1,0, new(.71f,-.27f,.96f, .83f)),
        Flip("Inward heelflip",   .55f,1.04f, -2, 1,0, new(.79f, .25f,.89f,-.86f)),
        Flip("Laser flip",        .62f,1.06f, -2,-2,0, new(1.15f,-.3f,.76f,-.87f)),
        Flip("360 hardflip",      .64f,1.06f,  2,-2,0, new(.82f,-.32f,.92f, .79f,2)),
        Flip("360 inward heel",   .65f,1.07f, -2, 2,0, new(.77f, .28f,1.02f,-.91f,2)),
        Flip("Nightmare flip",    .69f,1.07f,  4, 1,0, new(.57f, .21f,1.15f,.83f,2)),
        Flip("Double hardflip",   .71f,1.08f,  4,-1,0, new(.63f,-.25f,1.06f,.67f,2)),
        Flip("Dolphin flip",      .59f,1.05f,  1, 0,1, new(1.2f, .34f,.86f,-.94f))
    };

    // Rear hand = 0, lead hand = 1. X runs tail to nose, Z far to near.
    // A second grip reserves both hands; the suit takes over casting.
    internal readonly record struct GripPose(int Hand,float X,float Z,float Roll,float Yaw,float Lean,
        float Shift=0,float Lift=1.5f,float? OtherX=null,float OtherZ=0);
    // The authored grip lasts as long as the reach and release together.
    // Form.Seconds is the full minimum, just as it is for a flip.
    private static Form Grab(string name,float gripSeconds,float difficulty,float tilt,GripPose pose)
        => new Form(name,2*gripSeconds,difficulty,Tilt:tilt) { Grip = pose };

    private static readonly Form[] Grabs =
    {
        Grab("Nose grab",  .22f,1,     15, new(1, 18,-3, .08f, .16f,-.21f)),
        Grab("Tail grab",  .24f,1,    -22, new(0,-18, 3,-.11f,-.21f, .29f)),
        Grab("Near edge",  .17f,.98f,   6, new(0, -4, 7,-.46f, .12f,-.11f)),
        Grab("Far edge",   .31f,1.07f,-12, new(1,  4,-7, .54f,-.31f, .17f, 5)),
        Grab("Indy",       .19f,.99f,  -4, new(0,  0, 7,-.26f,-.39f, .18f, 3)),
        Grab("Melon",      .23f,1,     19, new(1,  1,-7, .31f,-.42f,-.23f, 8)),
        Grab("Method",     .27f,1.04f,-26, new(1,  6,-7, .69f,-.73f, .26f, 6,3)),
        Grab("Weddle",     .21f,1,      8, new(1,  3, 7,-.43f,-.14f,-.24f)),
        Grab("Japan air",  .28f,1.05f,-18, new(1,  8, 7,-.72f, .53f, .28f,-6,3)),
        Grab("Stalefish",  .26f,1.03f,-14, new(0, -7,-7, .51f, .37f, .22f,-5)),
        Grab("Crail",      .25f,1.03f, 23, new(0, 18, 3,-.21f,-.41f,-.31f,-4)),
        Grab("Nuclear",    .29f,1.06f, 28, new(0, 16,-5, .32f, .52f,-.39f, 4)),
        Grab("Seatbelt",   .26f,1.04f,-25, new(1,-16, 5,-.25f, .42f, .27f,-5)),
        Grab("Roast beef", .23f,1.01f,  4, new(0,  0,-7, .48f,-.24f,-.07f,-8,2)),
        Grab("Tindy",      .20f,.99f, -13, new(0,-13, 6,-.32f, .18f, .05f,-3)),
        Grab("Slob air",   .24f,1.02f, 14, new(1,  5, 7,-.36f,-.72f,-.18f, 5)),
        Grab("Lien air",   .25f,1.03f, -8, new(1,  2,-7, .57f,-.76f, .24f, 8)),
        Grab("Tailbone",   .28f,1.05f, 42, new(1, 18,-2, .12f, .22f,-.23f, 6,-2)),
        Grab("Cannonball", .25f,1.04f,  0, new(0,-18, 2,    0, .14f,    0, 0,3,18,-2)),
        Grab("Rocket air", .30f,1.06f, 36, new(1, 17,-4, .05f,-.11f,-.32f,-6,0,17,4)),
        Grab("Double tail",.29f,1.05f,-32, new(0,-17, 4,-.14f, .08f, .35f, 6,0,-17,-4)),
        Grab("Gorilla",    .24f,1.02f,  3, new(0, -8, 7,-.63f, .09f,-.11f, 0,1,8,7)),
        Grab("Double grab",.26f,1.04f, -7, new(0, -6, 7,-.14f,-.53f, .15f, 0,2,6,-7)),
        Grab("Truckdriver",.30f,1.07f, 12, new(1,  1,-7, .15f,1.19f,-.21f, 5,1,-1,7))
    };

    // X contact on the deck, pitch and yaw in the rail frame, then counterbalance.
    internal readonly record struct GrindPose(float Pivot,float Pitch,float Yaw,float Reach,float Lean,float Roll=0)
    {
        internal int QuarterTurns => (int)MathF.Round(Roll*2/MathF.PI);
    }
    private static Form Rail(string name,float seconds,float difficulty,float tilt,GrindPose pose)
        => new Form(name,seconds,difficulty,Tilt:tilt) { Grind = pose };

    private static readonly Form[] Grinds =
    {
        Rail("50-50",        .30f,1,      0, new(  0,    0,     0,1.33f,    0)),
        Rail("Nose grind",   .40f,1.05f,-10, new( 13,-.17f,     0,1.04f,-.24f)),
        Rail("Tail grind",   .35f,1.03f, 10, new(-13, .17f,     0,1.16f, .28f)),
        Rail("Boardslide",   .48f,1.1f,   0, new(  0,    0, 1.45f,1.63f, .10f)),
        Rail("Smith grind",  .37f,1.04f,  6, new(-10,-.15f, -.62f,1.26f, .16f)),
        Rail("Feeble grind", .39f,1.05f,  8, new(-10,-.19f,  .72f,1.45f, .32f)),
        Rail("Salad grind",  .38f,1.04f, 10, new(-12, .24f,  .49f,1.38f, .21f)),
        Rail("Suski grind",  .37f,1.04f,  9, new(-12, .19f, -.41f, .98f, .13f)),
        Rail("Crooked grind",.36f,1.03f, -7, new( 12,-.23f, -.51f,1.24f,-.26f)),
        Rail("Overcrook",    .39f,1.05f, -9, new( 12,-.19f,  .64f,1.41f,-.18f)),
        Rail("Willy grind",  .38f,1.04f, -8, new( 10, .18f,  .71f,1.12f,-.33f)),
        Rail("Overwilly",    .41f,1.06f,-10, new( 10, .16f, -.79f,1.46f,-.29f)),
        Rail("Lipslide",     .42f,1.06f,  5, new(  0,    0,-1.43f,1.47f, .25f)),
        Rail("Noseslide",    .36f,1.03f, -8, new( 15,-.12f, 1.19f,1.31f,-.26f)),
        Rail("Tailslide",    .35f,1.03f,  7, new(-15, .13f,-1.23f,1.27f, .26f)),
        Rail("Bluntslide",   .44f,1.07f, 12, new(-16, .65f, -.98f,1.54f, .36f)),
        Rail("Noseblunt",    .46f,1.08f,-11, new( 16,-.62f, 1.04f,1.51f,-.37f)),
        Rail("Darkslide",    .47f,1.09f, -4, new(  0,    0, 1.35f,1.33f,-.22f,3.141593f)),
        Rail("Primo slide",  .43f,1.07f,  6, new(  0,    0,   .1f,1.66f, .22f,1.570796f)),
        Rail("Hurricane",    .46f,1.08f, -9, new(-10,-.15f, 2.49f,1.61f,-.25f)),
        Rail("Barley grind", .45f,1.07f,  9, new(-10,-.14f,-2.43f,1.39f, .17f)),
        Rail("Revert 50-50", .40f,1.05f,  0, new(  0,    0, 3.14f,1.13f, .16f)),
        Rail("Flip to 50-50",.48f,1.1f,  -5, new(  0,    0,     0,1.56f,-.16f,6.283185f)),
        Rail("Shove-it slide",.46f,1.08f, 4, new(  0,    0, 4.53f,1.56f, .24f))
    };
}
