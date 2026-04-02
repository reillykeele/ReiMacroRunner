using Newtonsoft.Json;

namespace ReiMacroRunner.Data
{
    [JsonObject(MemberSerialization.OptIn)]
    public class Config
    {
        [JsonProperty]
        public IEnumerable<BatchMacro> BatchMacros { get; set; } = [];

        [JsonProperty]
        public IEnumerable<PythonScriptMacro> PythonMacros { get; set; } = [];
    }
}
