using Newtonsoft.Json;

namespace ReiMacroRunner.Data
{
    [JsonObject(MemberSerialization.OptIn)]
    public class Config
    {
        [JsonProperty]
        public string ScriptsFolderPath { get; set; } = string.Empty;
    }
}
