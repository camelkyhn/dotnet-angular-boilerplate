using System.Text.Json.Serialization;

namespace Boilerplate.Middleware.System
{
    public class EntityPropertyChange
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public object OldValue { get; set; }
        public object NewValue { get; set; }
    }
}