namespace IdentityAndStaff.Contracts;

/// <summary>
/// Public contract for other bounded contexts (ShiftManagement, SchedulingEngine) to ask whether an operator may
/// work on a service. Unknown operators or services answer <c>false</c>; they never raise an error.
/// </summary>
public interface IOperatorQualificationQuery
{
    Task<bool> IsQualifiedAsync(OperatorId operatorId, ServiceId serviceId, CancellationToken cancellationToken);
}
