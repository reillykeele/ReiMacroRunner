using System.Reflection;

namespace ReiMacroRunner.Data
{
    public class Macro
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public MethodInfo Method { get; set; }
    }
}
