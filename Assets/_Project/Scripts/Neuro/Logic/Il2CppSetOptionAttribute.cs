using System;

// IL2CPP finds this attribute by its full name in whatever assembly declares it, so the namespace is Unity's.
namespace Unity.IL2CPP.CompilerServices
{
    internal enum Option
    {
        NullChecks = 1,
        ArrayBoundsChecks = 2,
        DivideByZeroChecks = 3
    }

    // Turns one runtime check of the generated C++ on or off for an assembly, a type or a method. The player is built
    // with null and bounds checks everywhere, so a fault is an error in the console and not a corrupted heap; only
    // loops whose indices are fixed when their arrays are made go without them.
    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Struct | AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Delegate,
        Inherited = false, AllowMultiple = true)]
    internal sealed class Il2CppSetOptionAttribute : Attribute
    {
        public Il2CppSetOptionAttribute(Option option, object value)
        {
            Option = option;
            Value = value;
        }

        public Option Option { get; }

        public object Value { get; }
    }
}
