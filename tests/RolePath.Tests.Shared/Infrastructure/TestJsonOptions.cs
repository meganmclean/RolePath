using System.Text.Json;
using System.Text.Json.Serialization;

namespace RolePath.Tests.Shared.Infrastructure;

/// <summary>
/// The API's JSON format: web defaults with enums as strings.
/// Must match the options configured in RolePath.Api DependencyInjection (ConfigureHttpJsonOptions).
/// </summary>
public static class TestJsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };
}