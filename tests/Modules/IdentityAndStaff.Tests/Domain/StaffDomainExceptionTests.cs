using IdentityAndStaff.Domain.Exceptions;
using Xunit;

namespace IdentityAndStaff.Tests.Domain;

public sealed class StaffDomainExceptionTests
{
    [Fact]
    public void ValidationFailed_CarriesCodeAndField()
    {
        StaffDomainException error = new ValidationFailedException("code_a", "message", "field");

        Assert.Equal("code_a", error.ErrorCode);
        Assert.Equal("field", Assert.IsType<ValidationFailedException>(error).Field);
    }

    [Fact]
    public void Conflict_CarriesErrorCode()
    {
        StaffDomainException error = new ConflictException("code_b", "message");

        Assert.Equal("code_b", error.ErrorCode);
        Assert.IsType<ConflictException>(error);
    }

    [Fact]
    public void NotFound_CarriesErrorCode()
    {
        StaffDomainException error = new NotFoundException("code_c", "message");

        Assert.Equal("code_c", error.ErrorCode);
        Assert.IsType<NotFoundException>(error);
    }

    [Fact]
    public void Forbidden_CarriesErrorCode()
    {
        StaffDomainException error = new ForbiddenException("code_d", "message");

        Assert.Equal("code_d", error.ErrorCode);
        Assert.IsType<ForbiddenException>(error);
    }
}
