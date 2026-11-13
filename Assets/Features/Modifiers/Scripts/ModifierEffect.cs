using System;

namespace Features.Modifiers
{
    [Serializable]
    public abstract class ModifierEffect
    {
        public abstract void Apply(ModifierRuntimeData data);
        public abstract void Revert(ModifierRuntimeData data);
    }
}
