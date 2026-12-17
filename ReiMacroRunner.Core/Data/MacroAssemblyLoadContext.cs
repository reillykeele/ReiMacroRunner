using System.Reflection;
using System.Runtime.Loader;

namespace ReiMacroRunner.Data
{
    public class MacroAssemblyLoadContext : AssemblyLoadContext
    {
        public MacroAssemblyLoadContext() : base(isCollectible: true)
        {
        }

        protected override Assembly? Load(AssemblyName name)
        {
            return null; // default context
        }
    }
}
