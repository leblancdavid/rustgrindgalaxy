using System.Collections.Generic;

public sealed class PlayerLoadout
{
    public const int TrickCount = 3;

    public PlayerLoadout(ModuleInstance ollie, ModuleInstance grind, ModuleInstance flip, ModuleInstance grab, ModuleInstance ultimate = null)
    {
        Ollie = ollie;
        Grind = grind;
        _tricks = new ModuleInstance[TrickCount] { flip, grab, grab == null ? null : flip };
        Ultimate = ultimate;
    }

    public ModuleInstance Ollie { get; }

    public ModuleInstance Grind { get; }
    private readonly Dictionary<ModuleType,ModuleInstance> _gear = new();
    public IEnumerable<ModuleInstance> Worn => _gear.Values;
    internal void Wear(ModuleInstance item)
    {
        if (item.Gear == null || !RiderGear.Supports(item.ModuleType)) throw new System.ArgumentException("Expected rider gear.");
        _gear[item.ModuleType] = item;
    }
    internal PlayerLoadout WithoutGear(ModuleType type)
    {
        var preview = Copy();
        preview._gear.Remove(type);
        return preview;
    }

    private readonly ModuleInstance[] _tricks;
    public ModuleInstance TrickFor(int key) => key is >= 1 and <= TrickCount ? _tricks[key - 1] : null;
    public bool HasRangedAirTrick => System.Array.Exists(_tricks,item => item?.Trick?.HasAttack(ranged:true) == true);
    public void BindTrick(int key, ModuleInstance item)
    {
        if (key is < 1 or > TrickCount) throw new System.ArgumentOutOfRangeException(nameof(key));
        if (item.ModuleType is not (ModuleType.Grab or ModuleType.Flip))
            throw new System.ArgumentException("Numbered slots accept flips and grabs only.");
        _tricks[key - 1] = item;
    }

    private PlayerLoadout Copy(ModuleInstance replacement = null)
    {
        var preview = new PlayerLoadout(replacement?.ModuleType == ModuleType.Ollie ? replacement : Ollie,
            replacement?.ModuleType == ModuleType.Grind ? replacement : Grind, null, null,
            replacement?.ModuleType == ModuleType.Ultimate ? replacement : Ultimate);
        _tricks.CopyTo(preview._tricks,0);
        foreach (var piece in Worn) preview.Wear(piece);
        return preview;
    }

    // Preview a single replacement without mutating the rider's bindings.
    public PlayerLoadout WithModule(ModuleInstance item, int key = 1)
    {
        var preview = Copy(item);
        if (item.Gear != null) preview.Wear(item);
        if (item.ModuleType is ModuleType.Flip or ModuleType.Grab) preview.BindTrick(key,item);
        return preview;
    }
    public ModuleInstance Ultimate { get; }

    public IEnumerable<ModuleInstance> GetAllModules()
    {
        yield return Ollie;
        yield return Grind;
        var used = new HashSet<string>();
        foreach (var item in _tricks)
            if (item != null && used.Add(item.InstanceId)) yield return item;
        if (Ultimate != null) yield return Ultimate;
        foreach (var piece in Worn) yield return piece;
    }

    public ModuleInstance GetModule(ModuleType moduleType)
    {
        return moduleType switch
        {
            ModuleType.Ollie => Ollie,
            ModuleType.Grind => Grind,
            ModuleType.Flip or ModuleType.Grab => System.Array.Find(_tricks, item => item?.ModuleType == moduleType),
            ModuleType.Ultimate => Ultimate,
            _ => _gear.GetValueOrDefault(moduleType),
        };
    }
}
