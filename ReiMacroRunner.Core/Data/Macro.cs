using System.Reflection;

namespace ReiMacroRunner.Data
{
    public class Macro
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required MethodInfo Method { get; set; }
    }
}
