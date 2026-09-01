using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OpenHardwareMonitor.Api;

/// <summary>
/// Documents enums by name, matching the <see cref="System.Text.Json.Serialization.JsonStringEnumConverter"/>
/// used for the responses; Swashbuckle's schema generation does not see it.
/// </summary>
public sealed class EnumNameSchemaFilter : ISchemaFilter {

  public void Apply(OpenApiSchema schema, SchemaFilterContext context) {
    if (!context.Type.IsEnum)
      return;

    schema.Type = "string";
    schema.Format = null;
    schema.Enum.Clear();

    foreach (string name in Enum.GetNames(context.Type))
      schema.Enum.Add(new OpenApiString(name));
  }
}
