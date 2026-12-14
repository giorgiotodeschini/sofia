using IdentityAndStaff.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IdentityAndStaff.Infrastructure.Persistence;

/// <summary>
/// Saves changes and converts PostgreSQL unique violations (SQLSTATE 23505) into domain conflicts.
/// Concurrent duplicate writes are therefore resolved by the database, not by a read-then-write check.
/// </summary>
internal static class StaffDbContextExtensions
{
    private const string UniqueViolationSqlState = "23505";

    private static readonly IReadOnlyDictionary<string, (string Code, string Message)> ConstraintErrors =
        new Dictionary<string, (string, string)>(StringComparer.Ordinal)
        {
            ["EmailIndex"] = ("email_already_registered", "An operator account with this email already exists."),
            ["UserNameIndex"] = ("email_already_registered", "An operator account with this email already exists."),
            ["IX_Users_FiscalCode"] = ("fiscal_code_already_registered", "An operator with this fiscal code already exists."),
            ["IX_Users_VatNumber"] = ("vat_number_already_registered", "An operator with this VAT number already exists."),
            ["IX_Services_NormalizedName"] = ("service_name_already_exists", "A service with this name already exists."),
            ["UX_Qualifications_ActivePair"] = ("qualification_already_active", "An active qualification already exists for this operator and service."),
        };

    internal static async Task SaveStaffChangesAsync(this DbContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: UniqueViolationSqlState } postgres)
        {
            throw ToConflict(postgres);
        }
    }

    /// <summary>
    /// Translates a unique violation raised by an Identity store write (which saves changes internally).
    /// Returns null for any other database failure, which the caller must rethrow.
    /// </summary>
    internal static ConflictException? TryTranslateUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: UniqueViolationSqlState } postgres
            ? ToConflict(postgres)
            : null;

    internal static ConflictException ToConflict(PostgresException postgres)
    {
        if (postgres.ConstraintName is not null && ConstraintErrors.TryGetValue(postgres.ConstraintName, out var known))
        {
            return new ConflictException(known.Code, known.Message);
        }

        return new ConflictException("duplicate_value", "A record with the same unique value already exists.");
    }
}
