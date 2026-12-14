using IdentityAndStaff.Domain.Accounts;
using IdentityAndStaff.Domain.Exceptions;
using IdentityAndStaff.Contracts;
using IdentityAndStaff.Infrastructure.Invitations;
using Mediator;
using Microsoft.AspNetCore.Identity;

namespace IdentityAndStaff.Features.IssueOperatorInvitation;

internal sealed class IssueOperatorInvitationHandler(
    UserManager<ApplicationUser> userManager,
    OperatorInvitationIssuer invitationIssuer)
    : IRequestHandler<IssueOperatorInvitationCommand, IssueOperatorInvitationResponse>
{
    public async ValueTask<IssueOperatorInvitationResponse> Handle(IssueOperatorInvitationCommand command, CancellationToken cancellationToken)
    {
        var operatorId = new OperatorId(command.OperatorId);

        var user = await userManager.FindByIdAsync(operatorId.Value.ToString())
            ?? throw new NotFoundException("operator_not_found", "The operator does not exist.");

        var issued = await invitationIssuer.IssueAsync(user, cancellationToken);

        return new IssueOperatorInvitationResponse(issued.InvitationId, issued.ExpiresAt, issued.ActivationLink.AbsoluteUri);
    }
}
