namespace ReiMacroRunner.Data
{
    [AttributeUsage(AttributeTargets.Method)]
    public class MacroAttribute : Attribute
    {
        /// <summary>Stable ID for the macro. Defaults to <c>Namespace.Type.Method</c>.</summary>
        public string? Id { get; set; }
    }
}
