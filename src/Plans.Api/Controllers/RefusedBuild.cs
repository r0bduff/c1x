using Microsoft.AspNetCore.Mvc;
using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Api.Controllers;

internal static class RefusedBuild
{
    /// <summary>The 400 for a size the plan can't be built at: its blocking errors, keyed by code.</summary>
    public static ActionResult Refused(this ControllerBase controller, ConfigureResult configured)
    {
        foreach (var error in configured.Validation.Where(v => v.Severity == ValidationSeverity.Error))
            controller.ModelState.AddModelError(error.Code, error.Message);
        return controller.ValidationProblem(controller.ModelState);
    }
}
