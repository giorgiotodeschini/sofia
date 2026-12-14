using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace IdentityAndStaff.Infrastructure.Persistence;

/// <summary>Maps domain value objects and strongly-typed identifiers to their column types.</summary>
internal static class StaffValueConverters
{
    internal static readonly ValueConverter<OperatorId, Guid> OperatorIdConverter =
        new(id => id.Value, value => new OperatorId(value));

    internal static readonly ValueConverter<OperatorId?, Guid?> NullableOperatorIdConverter =
        new(id => id.HasValue ? id.Value.Value : null, value => value.HasValue ? new OperatorId(value.Value) : null);

    internal static readonly ValueConverter<ServiceId, Guid> ServiceIdConverter =
        new(id => id.Value, value => new ServiceId(value));

    internal static readonly ValueConverter<FiscalCode, string> FiscalCodeConverter =
        new(code => code.Value, value => FiscalCode.Create(value));

    internal static readonly ValueConverter<VatNumber, string> VatNumberConverter =
        new(vat => vat.Value, value => VatNumber.Create(value));

    internal static readonly ValueConverter<PersonName, string> PersonNameConverter =
        new(name => name.Value, value => PersonName.Create(value, "name"));
}
