
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using ValidationException = MediCare.Common.Exceptions.ValidationException;

namespace Appointment.Api.Features.Shared;

/// <summary>
/// Runs all registered FluentValidation validators before the request handler.
/// Each validator receives its own ValidationContext.
/// </summary>
public sealed class ValidationBehaviour<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehaviour(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle( TRequest request, RequestHandlerDelegate<TResponse> next,  CancellationToken ct)
    {
        if (!_validators.Any())
        {
            return await next();
        }

        // CHANGED: Create an independent context for each validator.
        var validationTasks = _validators.Select(async validator =>
        {
            var context = new ValidationContext<TRequest>(request);

            return await validator.ValidateAsync(context, ct);
        });

        var results = await Task.WhenAll(validationTasks);

        var failures = results
            .SelectMany(result => result.Errors)
            .Where(error => error is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await next();
        }

        var errors = failures
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(error => error.ErrorMessage)
                    .ToArray());

        throw new ValidationException(errors);
    }
}
