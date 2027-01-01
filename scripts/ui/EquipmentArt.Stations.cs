using Godot;

internal static partial class EquipmentArt
{
    // The same insignia is fitted to the physical lintel and to the deck plan.
    internal static Texture2D StationIcon(ShipDeck.Station station)
    {
        string key = "Station"+station;
        if (Icons.TryGetValue(key,out var icon)) return icon;
        string art = station switch
        {
            ShipDeck.Station.Mining => """
                <path fill="#58ff9c" d="M9 21h46l-8 29H17zM20 54h24l-3 6H23z"/>
                <path fill="#137253" d="M16 26h32l-5 18H21z"/>
                <path fill="#effff4" d="M24 40V29h5v11zm11 0V29h5v11zM7 18v11H2V18zm50 0h5v11h-5z"/>
                <path fill="#97ffba" d="M15 17 24 7l6 10zm13-8 7-7 10 15H34z"/>
                """,
            ShipDeck.Station.Workshop => """
                <path stroke="#ffb15a" stroke-width="5" d="M19 3v58M32 3v58M45 3v58M3 19h58M3 32h58M3 45h58"/>
                <path fill="#ff9045" d="M11 11h42v42H11z"/><path fill="#532d28" d="M16 16h32v32H16z"/>
                <path fill="#fff7c5" d="M32 19 45 32 32 45 19 32z"/>
                <path fill="#ff8d3a" d="M32 26 38 32 32 38 26 32z"/>
                """,
            ShipDeck.Station.Bridge => """
                <circle cx="32" cy="32" r="22" fill="none" stroke="#36dcef" stroke-width="4"/>
                <path fill="#a7faff" d="M3 42 60 5 38 61l-7-25z"/>
                <path fill="#238ba8" d="M31 36 60 5 38 61z"/>
                <path fill="#fff" d="M11 13h5V8h4v5h5v4h-5v5h-4v-5h-5z"/>
                """,
            ShipDeck.Station.Upgrades => """
                <path fill="#bc8aff" fill-rule="evenodd" d="M32 2 58 17v30L32 62 6 47V17zM32 9 12 21v22l20 12 20-12V21z"/>
                <path fill="#f8edff" d="M18 28 32 16 46 28v8L32 25 18 36z"/>
                <path fill="#cb9eff" d="M18 41 32 29 46 41 32 49z"/>
                """,
            _ => """
                <path fill="#ffa33c" d="M2 21h6v21H2zm9-5h7l5 9H11zm38 8 14 9-14 9z"/>
                <path fill="#ffda68" d="M11 26h12l5-9h10l8 10v15H11zM16 44h24v4H16z"/>
                <path fill="#fff6cb" d="M24 29h22v4H24zm22-6h4v21h-4z"/>
                <path fill="#513322" d="M27 26l3-6h6l5 6zM14 30h7v8h-7zm12 6h12v3H26z"/>
                """
        };
        return Icons[key] = RenderIcon(key,art);
    }
}
