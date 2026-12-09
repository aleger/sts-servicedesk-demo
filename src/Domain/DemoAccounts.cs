namespace StsServiceDesk.Domain;

/// <summary>
/// The three people baked into the demo database. The password is not a secret:
/// this repository is a fictional interview system, and the login page prints it.
/// A real product would not have a shared password, and would not commit one.
/// </summary>
public static class DemoAccounts
{
    public const string Password = "Demo-Passw0rd!";

    public const string TechnicianEmail = "alex.rivera@demo.servicedesk.test";
    public const string TechnicianName = "Alex Rivera";

    public const string CoordinatorEmail = "jordan.hale@demo.servicedesk.test";
    public const string CoordinatorName = "Jordan Hale";

    public const string ManagerEmail = "morgan.ellis@demo.servicedesk.test";
    public const string ManagerName = "Morgan Ellis";
}
