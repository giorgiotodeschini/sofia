using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using IdentityAndStaff.Domain.Exceptions;
using Mediator;

namespace IdentityAndStaff.Infrastructure.Validation;

/// <summary>
/// Runs every FluentValidation validator registered for a request before its handler executes.
/// Failures are reported as a <see cref="ValidationFailedException"/> carrying all field errors.
/// </summary>
public sealed class ValidationBehavior<TMessage, TResponse>(IEnumerable<IValidator<TMessage>> validators)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var validatorList = validators.ToList();
        if (validatorList.Count == 0)
        {
            return await next(message, cancellationToken);
        }

        var context = new ValidationContext<TMessage>(message);
        var results = await Task.WhenAll(validatorList.Select(validator => validator.ValidateAsync(context, cancellationToken)));
        var failures = results.SelectMany(result => result.Errors).Where(failure => failure is not null).ToList();

        if (failures.Count > 0)
        {
            throw ToException(failures);
        }

        return await next(message, cancellationToken);
    }

    private static ValidationFailedException ToException(IReadOnlyList<ValidationFailure> failures)
    {
        var errors = failures
            .GroupBy(failure => ToFieldName(failure.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

        var first = failures[0];
        return new ValidationFailedException(
            "validation_failed",
            first.ErrorMessage,
            ToFieldName(first.PropertyName),
            errors);
    }

    private static string ToFieldName(string propertyName) => JsonNamingPolicy.CamelCase.ConvertName(propertyName);
}
