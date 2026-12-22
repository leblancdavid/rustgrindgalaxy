using System.Collections.Generic;

public static class ModuleEffectResolver
{
    public static ResolvedModuleEffects ResolveModule(ModuleInstance module) => ResolveModules(new[] { module });

    public static ResolvedModuleEffects Resolve(PlayerLoadout? loadout)
        => loadout == null ? new ResolvedModuleEffects() : ResolveModules(loadout.GetAllModules());

    private static ResolvedModuleEffects ResolveModules(IEnumerable<ModuleInstance> modules)
    {
        var effects = new ResolvedModuleEffects();
        foreach (var module in modules)
        {
            foreach (var property in module.Properties)
            {
                var definition = ModulePropertyCatalog.GetDefinition(property.PropertyId);
                if (definition.ModuleType != module.ModuleType) continue;
                effects.Add(definition.Effect, property.BaseRollValue + property.RefinementLevel * 0.05f);
            }
        }
        return effects;
    }
}
