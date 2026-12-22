using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Plans.Data.Accounts;

namespace Plans.Api.Configuration;

/// <summary>Marks an action that reads <c>X-Device-Key</c>, so the OpenAPI document lists the header.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TakesDeviceKeyAttribute : Attribute;

/// <summary>
/// The device key header (EP-Paid-Plans/ST-01 Req 3, 7). Read from the request rather than bound as an action
/// parameter: MVC writes every argument to the log at Trace level, and a key is never logged.
/// </summary>
internal static class DeviceKeyHeader
{
    public static string? DeviceKey(this HttpRequest request) => request.Headers[Devices.Header];

    public static OpenApiOptions AddDeviceKeyHeader(this OpenApiOptions options) =>
        options.AddOperationTransformer((operation, context, _) =>
        {
            if (context.Description.ActionDescriptor.EndpointMetadata.OfType<TakesDeviceKeyAttribute>().Any())
                (operation.Parameters ??= []).Add(new OpenApiParameter
                {
                    Name = Devices.Header,
                    In = ParameterLocation.Header,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                });
            return Task.CompletedTask;
        });
}
