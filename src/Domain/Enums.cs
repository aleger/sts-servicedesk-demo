namespace StsServiceDesk.Domain;

/// <summary>
/// Theater equipment this desk knows how to dispatch. The number is stored in SQL Server.
/// Adding a value at the end is safe. Renumbering is not: existing rows would change meaning.
/// </summary>
public enum EquipmentType
{
    DigitalProjector = 1,
    SoundProcessor = 2,
    Screen = 3,
    Amplifier = 4,
    MediaServer = 5
}

/// <summary>
/// Numeric order is the dispatch-board sort. Urgent is the highest number on purpose.
/// </summary>
public enum WorkOrderPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4
}

public enum WorkOrderStatus
{
    Open = 1,
    Scheduled = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5
}

public enum QuoteStatus
{
    Draft = 1,
    Approved = 2,
    Sent = 3,
    Accepted = 4,
    Rejected = 5
}

public enum QuoteLineKind
{
    Part = 1,
    Labor = 2
}

public enum UserRole
{
    Technician = 1,
    Coordinator = 2,
    Manager = 3
}
