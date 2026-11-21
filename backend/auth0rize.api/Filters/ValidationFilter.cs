using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Auth0rize.Api.Filters;

public sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    e => e.Key,
                    e => e.Value!.Errors.Select(err => err.ErrorMessage).ToArray());

            var result = new ObjectResult(new
            {
                success = false,
                message = "Validation failed.",
                code = "VALIDATION",
                errors
            })
            {
                StatusCode = StatusCodes.Status422UnprocessableEntity
            };
            context.Result = result;
            return;
        }

        await next();
    }
}
