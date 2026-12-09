namespace StsServiceDesk.Api.Auth;

public static class Policies
{
    /// <summary>Coordinators run the board. Managers can do that work too.</summary>
    public const string CoordinatorOrManager = "CoordinatorOrManager";

    /// <summary>Approving, sending, and recording a customer's decision is a manager action.</summary>
    public const string ManagerOnly = "ManagerOnly";
}
