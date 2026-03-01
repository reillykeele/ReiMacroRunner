using Newtonsoft.Json;

namespace ReiMacroRunner.Data
{
    [JsonObject(MemberSerialization.OptIn)]
    public class BatchMacro
    {
        [JsonProperty]
        public string Name { get; set; }
        
        [JsonProperty]
        public string FilePath { get; set; }
    }
}
