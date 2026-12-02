using System.Text.Json;
using System.Text.Json.Serialization;

namespace RolePath.Api.Tests.Infrastructure;

internal static class TestJsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}