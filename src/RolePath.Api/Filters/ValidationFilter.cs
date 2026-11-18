using FluentValidation;

namespace RolePath.Api.Filters;

public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var command = context.Arguments
                          .OfType<T>()
                          .FirstOrDefault()
                      ?? throw new InvalidOperationException(
                          $"No argument of type {typeof(T).Name} was found.");

        var validationResult = await validator.ValidateAsync(command, context.HttpContext.RequestAborted);

        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .Select(error => error.ErrorMessage)
                        .ToArray());

            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }
}