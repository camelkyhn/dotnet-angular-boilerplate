using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Boilerplate.WebAPI.Filters
{
    public sealed class EnumNameSchemaFilter : ISchemaFilter
    {
        public const string ExtensionName = "x-enumNames";

        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (!context.Type.IsEnum || schema is not OpenApiSchema openApiSchema)
            {
                return;
            }

            var names = new JsonArray(Enum.GetNames(context.Type).Select(x => (JsonNode)JsonValue.Create(x)).ToArray());
            openApiSchema.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            openApiSchema.Extensions[ExtensionName] = new JsonNodeExtension(names);
        }
    }
}