using System.Collections.Generic;

public partial class PlayerController
{
    // Keep both steps of a queued combo visible after landing. Cast counts
    // include misses, while damage on the training deck counts actual hits.
    internal string PracticeResult { get; private set; } = "";
    private string _lastPracticeTrick = "";
    private enum ShatterOutcome { None, Missed, Chilled, Detonated }
    private ShatterOutcome _shatter;

    private void RecordPracticeTrick(bool completed)
    {
        var item = Loadout?.TrickFor(ActiveTrickKey);
        if (item?.Trick == null) return;
        var part = item.Trick.Slots.GetValueOrDefault(TrickTrigger.During);
        string result = IsGrabbing ? _normal.Gripped ? $"Held {_normal.Time:0.00}s" : "Tap" : "Complete";
        if (!completed)
            result = IsGrabbing ? "Unfinished. Release earlier." : "Unfinished. Start the flip earlier.";
        else if (part != null && IsGrabbing && !_normal.Gripped)
            result = $"Tap skipped {part.Active.Name}. Hold through reach.";
        else if (_shatter != ShatterOutcome.None)
        {
            string outcome = _shatter switch
            {
                ShatterOutcome.Missed => "Shatter missed. Move closer.",
                ShatterOutcome.Chilled => "Shatter chilled. Use it again before thaw.",
                _ => "Shatter detonated the chill."
            };
            result = IsGrabbing ? $"{result}   ·   {outcome}" : outcome;
            if (part?.ActiveId == "shatter") result += $"   ·   Casts: {_normal.Attacks}";
        }
        else if (part?.Active.Role == SubmoduleRole.Offense)
        {
            string outcome = part.Active.Mode switch
            {
                DuringMode.PerTarget when _normal.Attacks == 0 => $"Move within {RideUnits.Distance(SubmoduleCatalog.ContactRange)}.",
                DuringMode.PerTarget => $"Contacts: {_normal.Attacks}",
                DuringMode.Distance when _normal.Attacks == 0 => $"Travel {RideUnits.Distance(part.Active.DistancePixels)} to fire.",
                _ => $"Casts: {_normal.Attacks}"
            };
            result += $"   ·   {part.Active.Name}   ·   {outcome}";
        }
        else if (item.Synergy?.Kind == SynergyKind.HoldFast && _normal.Time + .00001f < ComboSynergy.GripSeconds)
            result += $"   ·   Hold Fast needs {ComboSynergy.GripSeconds:0.##}s of grip.";
        string line = $"{item.DisplayName}   /   {result}";
        PracticeResult = _lastPracticeTrick == "" ? line : $"{_lastPracticeTrick}\n{line}";
        _lastPracticeTrick = line;
    }
}
