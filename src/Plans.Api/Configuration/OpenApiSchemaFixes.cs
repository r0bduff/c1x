using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Plans.Api.Configuration;

/// <summary>
/// Two touches to the generated schemas so a generated TypeScript client gets exact types
/// (ST-08 Req 5): enums are marked as strings, and each variant of a polymorphic type (a cut, an
/// input, a summary value or cell) lists its discriminator (<c>kind</c> or <c>type</c>) as
/// required, so the client's union can always be narrowed on it.
/// </summary>
internal sealed class OpenApiSchemaFixes : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;

        if (type.IsEnum)
            schema.Type = JsonSchemaType.String;

        if (type.BaseType?.GetCustomAttribute<JsonPolymorphicAttribute>() is { TypeDiscriminatorPropertyName: { } discriminator }
            && schema.Properties?.ContainsKey(discriminator) == true)
        {
            schema.Required ??= new HashSet<string>();
            schema.Required.Add(discriminator);
        }

        return Task.CompletedTask;
    }
}
