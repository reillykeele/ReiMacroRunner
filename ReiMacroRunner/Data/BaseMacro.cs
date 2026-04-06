using Newtonsoft.Json;
using System.Windows;

namespace ReiMacroRunner.Data
{
    [JsonObject(MemberSerialization.OptIn)]
    public abstract class BaseMacro
    {
        [JsonProperty]
        public string Name { get; set; }

        public abstract void Macro_OnClick(object sender, RoutedEventArgs e);
        public abstract void Run();

    }
}
