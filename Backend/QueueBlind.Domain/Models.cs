namespace QueueBlind.Domain;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeletedAt { get; set; }
}
public class Organization : Entity { public string Name { get; set; } = ""; }
public class Location : Entity
{
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Category { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public ICollection<ServiceArea> Areas { get; set; } = [];
}
public class ServiceArea : Entity
{
    public Guid LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public string Name { get; set; } = "";
    public double AverageServiceMinutes { get; set; } = 5;
    public double? DepartureRatePerMinute { get; set; }
    public ICollection<ServiceCounter> Counters { get; set; } = [];
}
public class ServiceCounter : Entity
{
    public Guid ServiceAreaId { get; set; }
    public ServiceArea ServiceArea { get; set; } = null!;
    public string Name { get; set; } = "";
    public bool Active { get; set; }
}
public enum Source { Camera, Staff, Visitor }
public class QueueObservation : Entity
{
    public Guid ServiceAreaId { get; set; }
    public ServiceArea ServiceArea { get; set; } = null!;
    public Source Source { get; set; }
    public int Count { get; set; }
    public double Quality { get; set; } = 1;
    public DateTimeOffset ObservedAt { get; set; }
    public string ActorId { get; set; } = "";
}
public class QueueSnapshot : Entity
{
    public Guid ServiceAreaId { get; set; }
    public ServiceArea ServiceArea { get; set; } = null!;
    public double EstimatedCount { get; set; }
    public double Confidence { get; set; }
    public string Congestion { get; set; } = "";
    public DateTimeOffset ObservedAt { get; set; }
}
public class WaitPrediction : Entity
{
    public Guid ServiceAreaId { get; set; }
    public ServiceArea ServiceArea { get; set; } = null!;
    public double Minutes { get; set; }
    public double QueueLength { get; set; }
    public double? ActualMinutes { get; set; }
}
public class VisitorReport : Entity { public Guid ObservationId { get; set; } public QueueObservation Observation { get; set; } = null!; public double? WaitMinutes { get; set; } public string Status { get; set; } = "Pending"; }
public class StaffUpdate : Entity { public Guid ObservationId { get; set; } public QueueObservation Observation { get; set; } = null!; }
public class CameraDevice : Entity
{
    public Guid ServiceAreaId { get; set; }
    public ServiceArea ServiceArea { get; set; } = null!;
    public string Name { get; set; } = "";
    public string KeyHash { get; set; } = "";
    public DateTimeOffset? LastSeenAt { get; set; }
}
public class DetectionEvent : Entity { public Guid CameraDeviceId { get; set; } public CameraDevice CameraDevice { get; set; } = null!; public Guid ObservationId { get; set; } public QueueObservation Observation { get; set; } = null!; }
public class Notification : Entity { public string UserId { get; set; } = ""; public string Message { get; set; } = ""; public bool Read { get; set; } }
public class QueueSubscription : Entity
{
    public string UserId { get; set; } = "";
    public Guid ServiceAreaId { get; set; }
    public ServiceArea ServiceArea { get; set; } = null!;
    public int Threshold { get; set; }
    public bool Triggered { get; set; }
}
public class AuditLog : Entity { public Guid OrganizationId { get; set; } public string ActorId { get; set; } = ""; public string Action { get; set; } = ""; }
