using System.Text.Json;
using System.Text.Json.Serialization;

namespace RolePath.Web.ApiClients;

internal static class ApiJsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };
}