using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Features.RegisterOperator;
using Xunit;

namespace IdentityAndStaff.Tests.Features;

public sealed class RegisterOperatorMappingsTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ToApplicationUser_MapsEveryFieldAndNormalizesValues()
    {
        var command = new RegisterOperatorCommand("  Maria ", "Rossi", "rssmra80a01f205z", "01234567890", "  maria.rossi@example.org ", null);

        var user = command.ToApplicationUser(Now);

        Assert.Equal("Maria", user.FirstName.Value);
        Assert.Equal("Rossi", user.LastName.Value);
        Assert.Equal("RSSMRA80A01F205Z", user.FiscalCode.Value);
        Assert.Equal("01234567890", user.VatNumber.Value);
        Assert.Equal("maria.rossi@example.org", user.Email);
        Assert.Equal("maria.rossi@example.org", user.UserName);
        Assert.Equal(Now, user.RegisteredAt);
        Assert.True(user.IsPendingActivation);
    }

    [Fact]
    public void ToResponse_ExposesTheOperatorIdentifier()
    {
        var user = new RegisterOperatorCommand("Maria", "Rossi", "RSSMRA80A01F205Z", "01234567890", "m@example.org", null)
            .ToApplicationUser(Now);

        var response = user.ToResponse();

        Assert.Equal(user.Id, response.OperatorId);
    }

    [Fact]
    public void ToCommand_CopiesEveryRequestField()
    {
        var request = new RegisterOperatorRequest("Maria", "Rossi", "RSSMRA80A01F205Z", "01234567890", "m@example.org", ["Operator"]);

        var command = request.ToCommand();

        Assert.Equal(request.FirstName, command.FirstName);
        Assert.Equal(request.LastName, command.LastName);
        Assert.Equal(request.FiscalCode, command.FiscalCode);
        Assert.Equal(request.VatNumber, command.VatNumber);
        Assert.Equal(request.Email, command.Email);
        Assert.Equal(request.Roles, command.Roles);
    }
}
