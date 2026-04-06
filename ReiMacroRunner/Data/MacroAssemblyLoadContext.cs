using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Threading.Tasks;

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
