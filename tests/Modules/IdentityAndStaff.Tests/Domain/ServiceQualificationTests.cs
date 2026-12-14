using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;
using IdentityAndStaff.Domain.Qualifications;
using IdentityAndStaff.Domain.Services;
using Xunit;

namespace IdentityAndStaff.Tests.Domain;

public sealed class ServiceQualificationTests
{
    private static readonly DateTimeOffset Granted = new(2026, 2, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Revoked = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Service_Register_AssignsIdAndTrimsName()
    {
        var service = Service.Register("  Padova Suem 1 ");

        Assert.NotEqual(default, service.Id);
        Assert.Equal("Padova Suem 1", service.Name);
    }

    [Fact]
    public void Service_Register_WhenBlank_IsRejected()
    {
        var error = Assert.Throws<ValidationFailedException>(() => Service.Register(" "));

        Assert.Equal("service_name_required", error.ErrorCode);
    }

    [Fact]
    public void Grant_CreatesActiveQualificationWithGranterAndTime()
    {
        var operatorId = OperatorId.New();
        var serviceId = ServiceId.New();
        var granter = OperatorId.New();

        var qualification = OperatorServiceQualification.Grant(operatorId, serviceId, granter, Granted);

        Assert.True(qualification.IsActive);
        Assert.Equal(operatorId, qualification.OperatorId);
        Assert.Equal(serviceId, qualification.ServiceId);
        Assert.Equal(granter, qualification.GrantedBy);
        Assert.Equal(Granted, qualification.GrantedAt);
        Assert.Null(qualification.RevokedAt);
    }

    [Fact]
    public void Revoke_DeactivatesAndKeepsRevokerAndTime()
    {
        var qualification = OperatorServiceQualification.Grant(OperatorId.New(), ServiceId.New(), OperatorId.New(), Granted);
        var revoker = OperatorId.New();

        qualification.Revoke(revoker, Revoked);

        Assert.False(qualification.IsActive);
        Assert.Equal(revoker, qualification.RevokedBy);
        Assert.Equal(Revoked, qualification.RevokedAt);
        Assert.Equal(Granted, qualification.GrantedAt);
    }

    [Fact]
    public void Revoke_OfInactiveQualification_ThrowsNotFound()
    {
        var qualification = OperatorServiceQualification.Grant(OperatorId.New(), ServiceId.New(), OperatorId.New(), Granted);
        qualification.Revoke(OperatorId.New(), Revoked);

        var error = Assert.Throws<NotFoundException>(() => qualification.Revoke(OperatorId.New(), Revoked.AddDays(1)));

        Assert.Equal("qualification_not_active", error.ErrorCode);
    }
}
