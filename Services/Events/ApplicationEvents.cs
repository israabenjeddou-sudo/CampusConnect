namespace CampusConnect.Services.Events;

public sealed record BookingCreatedEvent(string CoachId, string SessionTitle);
public sealed record BookingCancelledEvent(string CoachId, string SessionTitle);
public sealed record PaymentRecordedEvent(string MemberId, decimal Amount);
public sealed record SubscriptionRequestedEvent(string PlanName);
