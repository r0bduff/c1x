using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;
using Plans.Api.Configuration;
using Plans.Data.Reference;

namespace Plans.Api.Controllers;

[ApiController]
[Route("api/v1/tools")]
public sealed class ToolsController(ToolCatalog catalog) : ControllerBase
{
    /// <summary>A fixed tool's model and footprint, shared by every plan.</summary>
    [HttpGet("{id}")]
    [EnableRateLimiting(ConfigureRateLimit.ToolPolicy)]
    [ProducesResponseType<ToolFile>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public IActionResult Get(string id)
    {
        if (catalog.Find(id) is not { } tool)
            return NotFound();

        Response.Headers.CacheControl = "public, max-age=86400";
        var version = tool.Spec.Version.ToString(CultureInfo.InvariantCulture);
        var tag = new EntityTagHeaderValue($"\"{tool.Spec.Id}-{version}\"");
        return File(tool.OpenJson(), "application/json", lastModified: null, entityTag: tag);
    }
}
