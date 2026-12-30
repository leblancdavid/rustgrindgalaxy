using Godot;
using System;

internal static partial class EquipmentArt
{
    // Independent of mineral and rarity. Use the same four marks at bag and socket sizes.
    public static string RoleName(SubmoduleRole role) => role == SubmoduleRole.Offense ? "Attack" : role.ToString();

    public static string RoleIcon(SubmoduleRole role)
    {
        string key = "Role" + role;
        if (Icons.ContainsKey(key)) return key;
        var (color,path) = role switch
        {
            SubmoduleRole.Offense => ("ff8264","M9 46L16 39L11 34L16 29L21 34L43 12L55 9L52 21L30 43L35 48L30 53L25 48L18 55Z"),
            SubmoduleRole.Defense => ("62d6ff","M11 15L32 8L53 15V30Q52 46 32 56Q12 46 11 30Z M32 16V47Q45 39 45 29V20Z"),
            SubmoduleRole.Movement => ("7bf2ab","M7 13H19L33 32L19 51H7L21 32Z M30 13H42L56 32L42 51H30L44 32Z"),
            _ => ("ffce62","M49 8L38 19L45 26L56 15Q61 35 41 36L21 56Q10 60 8 46L28 26Q28 6 49 8Z M14 47A3 3 0 1 0 20 47A3 3 0 1 0 14 47Z")
        };
        Icons[key] = RenderIcon(key,$"""
            <rect x="1" y="1" width="62" height="62" rx="16" fill="#091327"/>
            <path fill="#{color}" fill-rule="evenodd" d="{path}"/>
            """);
        return key;
    }

    public static readonly Color Loss = new("ff6b76");
    public static Color ChangeColor(float delta) => Mathf.IsZeroApprox(delta) ? GameUi.Muted :
        delta > 0 ? GameUi.Mint : Loss;

    // The contacts belong to every submodule, including installed ones. The
    // outline identifies the role and the center carries the effect symbol.
    public static Texture2D PartIcon(SubmoduleActive active)
    {
        if (Icons.TryGetValue(active.Id,out var icon)) return icon;
        var rim = active.Role switch
        {
            SubmoduleRole.Offense => "M19 7H45L55 17V45L45 55H19L9 45V17Z",
            SubmoduleRole.Defense => "M32 6 55 12V33Q55 49 32 57Q9 49 9 33V12Z",
            SubmoduleRole.Movement => "M8 7H44L57 31 44 55H8L11 31Z",
            _ => "M9 7H46L55 16V55H9Z"
        };
        var tint = Mineral(active.Mineral);
        string placement = active.Role is SubmoduleRole.Defense or SubmoduleRole.Movement
            ? "translate(16 14) scale(.66)" : "translate(15 14) scale(.71)";
        return Icons[active.Id] = RenderIcon(active.Name,$"""
            <path fill="#ffcb70" d="M0 14H64V22H0ZM0 28H64V36H0ZM0 42H64V50H0Z"/>
            <path fill="#ffedc2" d="M0 14H64V17H0ZM0 28H64V31H0ZM0 42H64V45H0Z"/>
            <path fill="#0a1221" d="M13 4H53L58 10V54L52 60H12L6 54V11Z"/>
            <path fill="#13233c" stroke="#{tint.ToHtml(false)}" stroke-width="3.5" stroke-linejoin="round" d="{rim}"/>
            <path fill="#{tint.ToHtml(false)}" fill-rule="evenodd" transform="{placement}" d="{PartMark(active.Id)}"/>
            """);
    }

    public static void DrawPart(Control canvas, Vector2 center, SubmoduleActive active, int size) =>
        canvas.DrawTextureRect(PartIcon(active),new Rect2(center-Vector2.One*(size*.5f),size,size),false);

    // 48-unit silhouettes. Keep the narrowest gaps open at the 35 px bag size.
    private static string PartMark(string id) => id switch
    {
        "flamethrower" => "M26 0Q25 14 34 19L38 11Q54 38 26 47Q37 39 23 26Q11 38 19 46Q-5 36 12 14L14 23Z",
        "blast_furnace" => "M24 0L30 15L45 6L37 22L48 28L32 32L35 47L23 36L10 46L14 30L0 26L11 19L6 5L20 14Z M24 17L17 26L25 32L31 24Z",
        "cinder_mortar" => "M4 24L17 23L13 14Q25 2 45 2Q44 22 32 34L23 30L22 44L12 34Z M29 11L24 16L31 23L36 18Z M2 46L6 32L15 41Z",
        "kiln_plating" => "M2 8L21 3V21H3Z M27 3L46 8L45 21H27Z M4 27H21V45L8 36Z M27 27H44L40 36L27 45Z",
        "backdraft" => "M2 5L23 12V45Q3 37 2 18Z M29 14L40 1L38 17L48 16L39 26L46 39L30 33Z",
        "heat_screen" => "M3 1H11V47H3Z M18 8H24V40H18Z M29 24L37 17H48V31H37Z",
        "rocket_kick" => "M21 2H36L31 21L47 30V38H15Z M1 11H16L14 17H5Z M0 26H12L10 32H4Z M13 42H46L42 47H10Z",
        "blast_lift" => "M1 20L24 1L47 20H33V26H15V20Z M14 30H22L18 43Z M26 30H35L29 48Z",
        "afterburner" => "M0 9H24L36 24L24 39H0L14 24Z M28 5H36L49 24L36 43H28L41 24Z",
        "breach_charge" => "M3 12H29V22L21 17L26 29L16 31L29 39V45H3Z M33 26L38 11L40 23L48 18L43 29L48 35L34 33Z M17 8Q17 1 32 1V7Q26 5 23 9Z",
        "smelter" => "M5 17H43L34 43H14Z M0 7H48V13H0Z M20 22L13 30L23 38L34 28L29 22Z",
        "thermal_scan" => "M2 6H16V12H8V19H2Z M32 6H46V19H40V12H32Z M2 29H8V36H16V42H2Z M32 36H40V29H46V42H32Z M13 25L23 11L34 25L24 36Z",
        "acid_spit" => "M24 0Q39 19 39 30A15 15 0 1 1 9 30Q9 20 24 0Z M15 29Q15 39 25 39V34Q20 34 20 29Z",
        "spore_bloom" => "M17 14Q11 0 25 1Q37 1 31 14Q44 7 47 20Q48 30 34 28Q46 41 32 46L24 36Q13 54 5 39L13 28Q-3 28 2 16Q6 7 17 14Z M24 16A7 7 0 1 0 24 30A7 7 0 1 0 24 16Z",
        "caustic_wake" => "M4 8H44L37 17H11Z M13 22L19 34L13 38L7 34Z M32 20L39 31L32 35L26 31Z M3 42L44 38V46H3Z",
        "repair_nanites" => "M17 3H31V17H45V31H31V45H17V31H3V17H17Z",
        "adaptive_shell" => "M24 1L46 11V25L32 20L24 9L16 20L2 25V11Z M2 30L15 25L21 30V46Z M46 30L33 25L27 30V46Z",
        "purge" => "M17 3L22 18L36 23L22 28L17 44L12 28L0 23L12 18Z M38 0L41 8L48 11L41 14L38 22L35 14L28 11L35 8Z M39 31L46 38L39 45L32 38Z",
        "spring_tendon" => "M24 0L43 16H29V21H19V16H5Z M9 25L42 20V27L9 32Z M9 36L42 31V38L9 43Z M15 47V44H40V47Z",
        "lubricant_burst" => "M6 7H26L45 16V25L22 18L16 27H1Z M39 28Q52 46 39 46Q26 46 39 28Z M0 33H22L18 40H0Z",
        "rebound" => "M0 9L8 5L22 30L33 12L25 8L46 2L45 23L39 18L22 42Z M3 43H14V48H3Z M31 43H45V48H31Z",
        "salvage_magnet" => "M3 16H16V28A8 8 0 0 0 32 28V16H45V27A21 21 0 0 1 3 27Z M3 3H16V11H3Z M32 3H45V11H32Z",
        "prospector" => "M4 3Q36 0 45 39L31 24L9 47L1 39L24 16Z",
        "reclaimer" => "M2 19L18 1L32 12L38 6L40 24L22 21L27 17L18 11L9 21Z M46 29L30 47L16 36L10 42L8 24L26 27L21 31L30 37L39 27Z",
        "ice_lance" => "M2 46L13 24L46 1L25 35Z M17 27L38 10L24 28Z",
        "frost_nova" => "M20 1H28V17L42 9L46 16L32 24L46 32L42 39L28 31V47H20V31L6 39L2 32L16 24L2 16L6 9L20 17Z",
        "shatter" => "M20 1L15 21L25 25L18 46L3 32L2 15Z M28 2L45 15V34L25 46L34 22L23 17Z",
        "ice_aegis" => "M3 9L24 2L45 9L39 32L24 45L9 32Z M24 8L15 25L24 37L33 25Z",
        "cold_snap" => "M1 5L20 15V23L1 17Z M47 5L28 15V23L47 17Z M1 43L20 33V25L1 31Z M47 43L28 33V25L47 31Z",
        "softfall" => "M1 23A23 21 0 0 1 47 23Z M4 27H12L21 37H27L36 27H44L30 44H18Z",
        "updraft" => "M24 2L46 22H33L24 14L15 22H2Z M24 21L46 41H33L24 33L15 41H2Z",
        "vector_jets" => "M14 5H31L24 18L48 23L24 30L31 43H14L1 30L11 24L1 18Z",
        "air_brake" => "M4 4H13V44H4Z M19 10H26V38H19Z M31 24L46 9V39Z",
        "rail_magnet" => "M4 26V16A20 16 0 0 1 44 16V26H31V17A7 6 0 0 0 17 17V26Z M0 32H48V39H39V47H32V39H16V47H9V39H0Z",
        "trajectory_lens" => "M0 34Q14 -22 42 21L48 14L47 36L27 30L35 26Q16 0 8 36Z M29 40H47V46H29Z",
        "cryo_lock" => "M3 19H9V13A15 13 0 0 1 39 13V19H45V45H3Z M16 19H32V13A8 6 0 0 0 16 13Z M24 23L18 30L24 41L30 30Z",
        "chain_lightning" => "M28 0H41L28 18H44L15 48L21 27H5Z M0 7H15L9 15H0Z M34 40L41 33H48V40Z",
        "velocity_cannon" => "M14 12H32L47 24L32 36H14Z M1 9H9V17H1Z M0 21H9V27H0Z M3 31H9V39H3Z",
        "static_discharge" => "M12 0L29 12L17 17L34 29L24 30L37 48L9 28L19 25L3 14L16 10Z M32 16L45 4L42 19Z M4 33L15 41L1 46Z",
        "mirror_coil" => "M2 6H11V42H2Z M16 24L41 4L46 11L30 23L37 29L43 23L47 43L27 40L32 35Z",
        "flash_step" => "M16 2H29L18 22H28L10 46L14 29H3Z M33 7H46L31 29H42L23 46L29 24H24Z",
        "capacitor_guard" => "M4 8H16V2H32V8H44V32L24 45L4 32Z M25 10L13 26H22L20 37L35 20H27L32 10Z",
        "rail_accelerator" => "M4 3H15L26 17L15 31H4L15 17Z M23 3H34L45 17L34 31H23L34 17Z M0 36H48V43H0Z",
        "momentum_bank" => "M2 4H39V11H2Z M2 37H39V44H2Z M20 14H30L44 24L30 34H20L34 24Z M4 20H23V28H4Z",
        "quickshift" => "M0 15L17 0V10H43V20H0Z M48 33L31 48V38H5V28H48Z",
        "overcharger" => "M19 0H32L24 14H36L13 40L18 23H6Z M31 32H38V24H44V32H48V38H44V46H38V38H31Z",
        "dynamo" => "M24 1A23 23 0 1 0 24 47A23 23 0 1 0 24 1Z M20 7V21L8 28Q4 13 20 7Z M28 7L40 26L28 21Z M10 34L24 27L37 34Q24 47 10 34Z",
        "relay" => "M0 0H18V14H13V20H35V14H30V0H48V14H42V27H28V33H34V48H14V33H20V27H6V14H0Z",
        "prism_beam" => "M2 21H14L24 3L33 20L47 12V21L30 26L23 16L12 36H25L23 30L32 28L39 44H0L9 28H2Z",
        "judgment_mark" => "M21 0H27V7L41 14V21H48V27H41V34L27 41V48H21V41L7 34V27H0V21H7V14L21 7Z M24 13L13 19V30L24 35L35 30V19Z M24 18L30 24L24 30L18 24Z",
        "halo_blades" => "M1 23Q3 0 36 3L22 17L15 12Z M36 8Q54 19 34 44L30 25L38 22Z M28 45Q9 51 1 26L19 30L16 38Z",
        "hardlight_shield" => "M2 9L24 1L46 9V23Q46 36 24 47Q2 36 2 23Z M24 9V38Q39 29 39 21V15Z",
        "safety_net" => "M3 2H10V12L24 22L38 12V2H45V33L24 46L3 33Z M10 20V29L20 36V29Z M38 20V29L28 36V29Z",
        "sanctuary" => "M0 33A24 26 0 0 1 48 33H40A16 18 0 0 0 8 33Z M0 37H48V44H0Z M24 18L31 26L24 34L17 26Z",
        "gyroscope" => "M24 1A23 23 0 1 1 24 47A23 23 0 1 1 24 1Z M24 8A16 16 0 1 0 24 40A16 16 0 1 0 24 8Z M10 21H38V27H10Z",
        "balance_servo" => "M0 14H48V22H0Z M24 25L38 43H10Z M3 3H13V10H3Z M35 3H45V10H35Z",
        "guide_rails" => "M0 46L15 3H22L12 46Z M48 46L33 3H26L36 46Z M22 22H26V32H22Z M21 37H27V46H21Z",
        "target_lock" => "M2 2H19V9H9V19H2Z M46 2H29V9H39V19H46Z M2 46H19V39H9V29H2Z M46 46H29V39H39V29H46Z M24 15A9 9 0 1 0 24 33A9 9 0 1 0 24 15Z",
        "survey_pulse" => "M24 1A23 23 0 1 0 47 24H40A16 16 0 1 1 24 8Z M19 19L46 2L29 29L17 31Z",
        "combo_keeper" => "M23 4Q36 0 44 10Q50 20 38 30L32 24Q46 9 29 10L18 21L12 15Z M25 44Q12 48 4 38Q-2 28 10 18L16 24Q2 39 19 38L30 27L36 33Z M12 31L31 12L36 17L17 36Z",
        "executioner" => "M4 10L14 1H34L44 10V29L36 32V44H12V32L4 29Z M10 15L21 20L18 26H11Z M38 15L27 20L30 26H37Z M21 34H27V44H21Z",
        "gravity_well" => "M43 13Q15 -4 6 28Q0 8 20 2Q35 -2 43 13Z M4 34Q36 52 42 20Q49 42 27 46Q13 48 4 34Z M24 13A11 11 0 1 0 24 35A11 11 0 1 0 24 13Z",
        "void_rupture" => "M30 0L22 18L34 23L14 48L18 29L7 24Z M5 5L17 11L9 16Z M42 42L29 37L39 30Z",
        "siphon_veil" => "M1 6L16 12V22L8 18L21 40L13 37L1 24Z M47 6L32 12V22L40 18L27 40L35 37L47 24Z M24 1Q36 30 24 30Q12 30 24 1Z",
        "phase_skin" => "M1 12L21 2V12L9 18V32L1 27Z M47 36L27 46V36L39 30V16L47 21Z M24 14L34 24L24 34L14 24Z",
        "dread_field" => "M1 24L11 7L24 14L37 7L47 24L34 39L24 44L14 39Z M8 19L21 23V30L13 27Z M40 19L27 23V30L35 27Z",
        "shadow_dash" => "M0 8H13L24 24L13 40H0L11 24Z M18 4L48 24L18 44L30 24Z",
        "slipstream" => "M0 8Q19 8 29 17L32 6L48 24L29 38L30 27Q16 16 0 16Z M0 24Q17 24 25 35L19 42Q12 32 0 32Z",
        "ghost_descent" => "M11 2H37V24H47L24 46L1 24H11Z M16 9H22V18H16Z M26 9H32V18H26Z",
        "threat_fade" => "M0 24Q24 -5 48 24Q24 53 0 24Z M24 14A10 10 0 1 0 24 34A10 10 0 1 0 24 14Z M24 18A6 6 0 1 0 24 30A6 6 0 1 0 24 18Z M3 40L40 3L45 8L8 45Z",
        "null_signal" => "M2 7L8 1L24 17L40 1L46 7L30 24L46 41L40 47L24 31L8 47L2 41L18 24Z",
        "entropy_tag" => "M1 1H24L47 24L24 47L1 24Z M8 8H17V17H8Z M32 18L18 32L24 38L38 24Z",
        _ => throw new ArgumentOutOfRangeException(nameof(id),id,"Missing part icon")
    };
}
