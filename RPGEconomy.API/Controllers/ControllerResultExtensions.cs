using Microsoft.AspNetCore.Mvc;
using RPGEconomy.Domain.Common;

namespace RPGEconomy.API.Controllers;

internal static class ControllerResultExtensions
{
    public static IActionResult ToOkOrNotFound<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess ? controller.Ok(result.Value) : controller.NotFound(result.Error);

    public static IActionResult ToOkOrBadRequest<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess ? controller.Ok(result.Value) : controller.BadRequest(result.Error);

    public static IActionResult ToNoContentOrNotFound(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.NoContent() : controller.NotFound(result.Error);

    public static IActionResult ToNoContentOrBadRequest(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.NoContent() : controller.BadRequest(result.Error);

    public static IActionResult ToOkOrDetectedFailure(this ControllerBase controller, Result result)
    {
        if (result.IsSuccess)
            return controller.Ok();

        return IsNotFound(result.Error) ? controller.NotFound(result.Error) : controller.BadRequest(result.Error);
    }

    public static IActionResult ToOkOrDetectedFailure<T>(this ControllerBase controller, Result<T> result)
    {
        if (result.IsSuccess)
            return controller.Ok(result.Value);

        return IsNotFound(result.Error) ? controller.NotFound(result.Error) : controller.BadRequest(result.Error);
    }

    private static bool IsNotFound(string? error) =>
        !string.IsNullOrWhiteSpace(error) &&
        (error.Contains("не найден", StringComparison.OrdinalIgnoreCase) ||
         error.Contains("РЅРµ РЅР°Р№РґРµРЅ", StringComparison.OrdinalIgnoreCase) ||
         error.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
         error.Contains("was not found", StringComparison.OrdinalIgnoreCase));
}
