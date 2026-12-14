using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;
using Xunit;

namespace IdentityAndStaff.Tests.Domain;

public sealed class IdentifiersTests
{
    [Fact]
    public void OperatorId_WrapsTheGivenGuid()
    {
        var value = Guid.NewGuid();

        Assert.Equal(value, new OperatorId(value).Value);
    }

    [Fact]
    public void OperatorId_WithEqualGuids_AreEqual()
    {
        var value = Guid.NewGuid();

        Assert.Equal(new OperatorId(value), new OperatorId(value));
        Assert.NotEqual(OperatorId.New(), OperatorId.New());
    }

    [Fact]
    public void OperatorId_RejectsEmptyGuid()
    {
        var error = Assert.Throws<ValidationFailedException>(() => new OperatorId(Guid.Empty));

        Assert.Equal("invalid_operator_id", error.ErrorCode);
        Assert.Equal("operatorId", error.Field);
    }

    [Fact]
    public void ServiceId_WrapsTheGivenGuid()
    {
        var value = Guid.NewGuid();

        Assert.Equal(value, new ServiceId(value).Value);
    }

    [Fact]
    public void ServiceId_WithEqualGuids_AreEqual()
    {
        var value = Guid.NewGuid();

        Assert.Equal(new ServiceId(value), new ServiceId(value));
    }

    [Fact]
    public void ServiceId_RejectsEmptyGuid()
    {
        var error = Assert.Throws<ValidationFailedException>(() => new ServiceId(Guid.Empty));

        Assert.Equal("invalid_service_id", error.ErrorCode);
    }
}
