using FluentValidation;
using MediatR;
using ValidationException = MediCare.Common.Exceptions.ValidationException;

namespace Patient.Api.Features.Shared;

/// <summary>
/// MediatR pipeline step that runs all validators before the handler, so business code can assume its input
/// is already valid.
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

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        // No validators for this request type: carry on.
        if (!_validators.Any()) return await next();

        var context = new ValidationContext<TRequest>(request);
        // Run all validators together and collect every failure, so the client sees all problems at once.
        var results = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, ct)));

        var failures = results.SelectMany(r => r.Errors)
                              .Where(f => f is not null)
                              .ToList();

        if (failures.Count == 0) return await next();

        var errors = failures
            .GroupBy(f => f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).ToArray());

        // Group the messages by property (field to list of messages); this is what becomes the HTTP 400
        // response.
        throw new ValidationException(errors);
    }
}