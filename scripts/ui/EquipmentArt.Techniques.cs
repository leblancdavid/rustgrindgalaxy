using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class EquipmentArt
{
    // One disc per authored technique. Mineral bands are applied when the disc
    // is drawn, so two copies with different sockets reuse the same texture.
    private static readonly Dictionary<(ModuleType,int),Texture2D> Discs = new();

    internal static Texture2D TechniqueIcon(ModuleType type,int variant)
    {
        if (Discs.TryGetValue((type,variant),out var icon)) return icon;
        var form = TrickModule.Technique(type,variant);
        string art = type switch
        {
            ModuleType.Flip => FlipMark(form),
            ModuleType.Grab => GripMark(form),
            ModuleType.Grind => RailMark(form.Grind),
            ModuleType.Ultimate when variant == 1 =>
                """<path d="M32 5 38 21 54 13 45 29 58 35 41 38 44 54 32 43 19 54 22 38 6 35 19 29 10 13 26 21Z M32 21 24 32 32 41 40 32Z" fill-rule="evenodd"/>""",
            ModuleType.Ultimate when variant == 2 =>
                """<circle cx="32" cy="31" r="12"/><path d="M7 43Q0 32 42 12Q22 25 13 36Q27 37 51 23Q61 15 50 15Q65 13 55 26Q36 45 13 47Q26 51 43 42Q22 59 7 43Z"/>""",
            _ => ""
        };
        return Discs[(type,variant)] = art.Length == 0 ? Icon(SlotIcon(type)) : RenderIcon(form.Name,$"""
            <circle cx="32" cy="33" r="31" fill="#637a9a"/>
            <circle cx="32" cy="31" r="30" fill="#fff"/>
            <path fill="#b3c5dd" d="M3 38Q17 61 51 51A29 29 0 0 1 3 38Z"/>
            <g fill="#101c33">{art}</g>
            """);
    }

    // Pose coordinates run from tail to nose and from the far to the near
    // edge. Keep the nose on the right, even when the rider reverses.
    private static string GripMark(TrickModule.Form form)
    {
        var grip = form.Grip;
        bool two = grip.OtherX.HasValue;
        string Glove(float x,float z,int hand)
        {
            // Separate the wrists when both hands share an edge, and leave
            // the middle of the deck visible between opposing fingertips.
            int offset = Mathf.RoundToInt(.84f*x);
            if (two && grip.Z*grip.OtherZ > 0) offset = Math.Sign(x)*11;
            int y = 31 + Math.Sign(z)*(two ? 5 : 2);
            string scale = two ? ".78" : Math.Abs(x) >= 14 ? ".88" : "1";
            return $"""
                <g transform="translate({32+offset} {y}) scale({(hand == 0 ? -1 : 1)} {(z > 0 ? -1 : 1)}) scale({scale})">
                  <path d="M-7-21H7V-13H-7Z"/>
                  <path fill="#fff" stroke="#101c33" stroke-width="3" stroke-linejoin="round"
                    d="M-7-15H7L11-10V0Q11 4 7 4H-4Q-9 4-9 0V-4L-11-1Q-16-1-13-7L-11-11Z"/>
                  <path d="M-4-6H-1V4H-4ZM3-6H6V4H3Z"/>
                </g>
                """;
        }
        // Techniques such as Nose grab and Tailbone share a grip. Tilt
        // the whole diagram together, with the screen's Y axis inverted.
        return $"""
            <g transform="rotate({-Mathf.RoundToInt(form.Tilt)} 32 31)">
              <path d="M5 27Q8 20 18 22H45Q56 20 60 31Q56 42 45 40H18Q8 42 5 35Z"/>
              <path fill="#fff" d="M10 27H14V35H10ZM47 26 55 31 47 36 49 31Z"/>
              {Glove(grip.X,grip.Z,grip.Hand)}
              {(grip.OtherX is float x ? Glove(x,grip.OtherZ,1-grip.Hand) : "")}
            </g>
            """;
    }

    private static string RailMark(TrickModule.GrindPose rail)
    {
        int span = 13 + Mathf.RoundToInt(10*Mathf.Abs(Mathf.Cos(rail.Yaw)));
        int angle = Mathf.Clamp(Mathf.RoundToInt(-rail.Pitch*80),-24,24);
        int contact = Mathf.RoundToInt(rail.Pivot*.55f);
        // Keep the spark above the point of contact, even on steep slides.
        // Mirror the sweep for the opposite entry and curl it for a spin.
        int height = 29 + Mathf.RoundToInt(contact*Mathf.Tan(Mathf.DegToRad(angle)));
        string spark = rail.QuarterTurns == 4 ? "M-9 0A12 12 0 1 1 12-10H17L9 0 1-10H6A6 6 0 1 0-3-5Z" :
            Math.Abs(rail.Yaw) > 2 ? "M-4 0Q-29-16 2-19V-23L15-16 2-8V-13Q-14-11 5 0Z" :
            rail.Yaw != 0 ? "M-4 0 -17-10 -8-8 -13-19 0-12 5-20 6-9 16-13 5 0Z" :
            "M-4 0 -18-13 -7-9 -9-22 2-12 12-19 8-8 18-11 5 0Z";
        string edge = rail.QuarterTurns switch
        {
            2 => "M19 32V25H25V32ZM39 32V25H45V32Z",
            1 => "M14 25H50V29H14Z",
            _ => ""
        };
        return $"""
            <path d="M12 42H52V48H46V53H39V48H25V53H18V48H12Z"/>
            <path transform="translate({32+contact} {height}) scale({(rail.Yaw < 0 ? -1 : 1)} 1)" d="{spark}"/>
            <g transform="rotate({angle} 32 36)">
              <path d="M{32-span} 32h{span*2}l-5 7H{37-span}Z{edge}"/>
            </g>
            """;
    }

    private static (int Width,string Path) HalfTurns(int turns)
    {
        const string one = "M0 1H5V17H0Z";
        const string five = "M0 1H5L9 12 12 1H17L11 17H6Z";
        return Math.Abs(turns) switch
        {
            1 => (5,one),
            2 => (13,one+"M8 1H13V17H8Z"),
            3 => (21,one+"M8 1H13V17H8ZM16 1H21V17H16Z"),
            4 => (23,one+"M7 1H12L15 12 18 1H23L18 17H12Z"),
            5 => (17,five),
            6 => (23,five+"M19 1H23V17H19Z"),
            _ => throw new ArgumentOutOfRangeException(nameof(turns))
        };
    }

    // Engrave the axis as a cutout so X cannot read as part of a Roman
    // numeral. SVG paths stay legible on the HUD without a font dependency.
    private static string FlipMark(TrickModule.Form form)
    {
        var axes = TrickModule.Axes(form).ToArray();
        string art = axes.Length == 1 ? $"""
            <path transform="{(axes[0].Turns < 0 ? "translate(64 0) scale(-1 1)" : "translate(0 0)")}"
              d="M11 20Q26 1 46 13L50 9 51 20H38L41 17Q26 10 11 20ZM53 42Q38 61 18 49L14 53 13 42H26L23 45Q38 52 53 42Z"/>
            """ : "";
        // Keep the axis badges aligned, with room for a minus before a
        // reversed rotation. A three-axis Corkscrew uses the full face.
        bool signed = axes.Any(a => a.Turns < 0);
        int column = signed ? 31 : 23;
        int widest = axes.Max(a => HalfTurns(a.Turns).Width);
        string scale = axes.Length switch {
            3 => ".83 .72", 2 => column+widest > 46 ? ".8 1" : ".94 1",
            _ => column+widest > 50 ? ".9 1" : "1 1"
        };
        for (int i=0;i<axes.Length;i++)
        {
            var (axis,_,turns) = axes[i];
            string letter = axis switch
            {
                "X" => "M4 4 14 14M4 14 14 4",
                "Y" => "M4 4 9 10 14 4M9 10V15",
                _ => "M3 4H14L4 14H15"
            };
            var (width,number) = HalfTurns(turns);
            int y = axes.Length switch { 1 => 22, 2 => 12+20*i, _ => 9+15*i };
            art += $"""
                <g transform="translate(32 {y}) scale({scale}) translate({-(column+widest)/2} 0)">
                  <rect width="18" height="18" rx="3"/>
                  <path fill="none" stroke="#fff" stroke-width="3.6" d="{letter}"/>
                  {(turns < 0 ? """<path d="M20 7H29V11H20Z"/>""" : "")}
                  <path transform="translate({column+(widest-width)/2} 0)" d="{number}"/>
                </g>
                """;
        }
        return art;
    }
}
