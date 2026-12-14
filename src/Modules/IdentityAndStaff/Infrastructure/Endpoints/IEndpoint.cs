using Microsoft.AspNetCore.Routing;

namespace IdentityAndStaff.Infrastructure.Endpoints;

/// <summary>
/// One Minimal API endpoint per vertical slice. Implementations live with their slice and are discovered
/// by <see cref="IdentityAndStaffModule.MapIdentityAndStaffEndpoints"/>; the host never declares routes itself.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder endpoints);
}
