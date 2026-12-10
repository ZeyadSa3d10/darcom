using Domain.Common;
using Domain.Enums;

namespace Domain.Entities;

public sealed class PurchaseRequest : EntityBase
{
    public string RequestNumber { get; set; } = string.Empty;
    public int PropertyId { get; set; }
    public int BuyerId { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    // Step 2 — customer information.
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? WhatsAppNumber { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public string? NationalId { get; set; }
    public string? PreferredContact { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }

    // Step 3 — purchase information.
    public string? PaymentMethod { get; set; }
    public bool FinancingRequired { get; set; }
    public DateTime? PreferredAppointment { get; set; }
    public string? Timeline { get; set; }
    public string? AdminNotes { get; set; }

    public Property Property { get; set; } = null!;
    public User Buyer { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public sealed class BookingRequest : EntityBase
{
    public string RequestNumber { get; set; } = string.Empty;
    public int PropertyId { get; set; }
    public int RenterId { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? WhatsAppNumber { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Duration { get; set; }
    public string? Notes { get; set; }
    public string? AdminNotes { get; set; }
    public int? SuggestedPropertyId { get; set; }
    public DateTime? SuggestedStartDate { get; set; }
    public DateTime? SuggestedEndDate { get; set; }
    public string? SuggestionStatus { get; set; }

    public Property Property { get; set; } = null!;
    public Property? SuggestedProperty { get; set; }
    public User Renter { get; set; } = null!;
}

/// <summary>
/// Confirmed rental reservation period for a property.
/// Prevents overlapping confirmed bookings and lets owners view rental periods.
/// </summary>
public sealed class RentalPeriod : EntityBase
{
    public int PropertyId { get; set; }
    public int? BookingRequestId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string RenterName { get; set; } = string.Empty;
    public string? RenterPhone { get; set; }
    public string? Notes { get; set; }

    public Property Property { get; set; } = null!;
    public BookingRequest? BookingRequest { get; set; }
}

/// <summary>
/// Broker request submitted for rental or purchase on a property.
/// </summary>
public sealed class BrokerPropertyRequest : EntityBase
{
    public int BrokerId { get; set; }
    public int PropertyId { get; set; }
    public string? ClientName { get; set; }
    public string? ClientPhone { get; set; }
    public PropertyPurpose Purpose { get; set; } = PropertyPurpose.Sale;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public string? Notes { get; set; }

    public User Broker { get; set; } = null!;
    public Property Property { get; set; } = null!;
}

/// <summary>
/// Customer or Broker property requirement (lead when no matching property is available).
/// </summary>
public sealed class PropertyRequirement : EntityBase
{
    public int? UserId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? WhatsAppNumber { get; set; }
    public PropertyPurpose Purpose { get; set; } = PropertyPurpose.Sale;

    public int? PropertyTypeId { get; set; }
    public int? VillageId { get; set; }
    public int? ZoneId { get; set; }
    public string? ManualVillageName { get; set; }
    public string? ManualZoneName { get; set; }

    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? Area { get; set; }
    public int? Bedrooms { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? DesiredAmenities { get; set; }
    public string? Notes { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public int? AssignedStaffId { get; set; }

    public User? User { get; set; }
    public PropertyType? PropertyType { get; set; }
    public Village? Village { get; set; }
    public Zone? Zone { get; set; }
    public User? AssignedStaff { get; set; }
}

public sealed class Payment : EntityBase
{
    public int? PurchaseRequestId { get; set; }
    public int? BookingRequestId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string? Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? TransactionRef { get; set; }

    public PurchaseRequest? PurchaseRequest { get; set; }
    public BookingRequest? BookingRequest { get; set; }
}

/// <summary>User-owned files (IDs, contracts). Property media lives in Property* tables.</summary>
public sealed class Document : EntityBase
{
    public int? UserId { get; set; }
    public int? PurchaseRequestId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? Type { get; set; }

    public User? User { get; set; }
    public PurchaseRequest? PurchaseRequest { get; set; }
}

public sealed class AuditLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }

    public User? User { get; set; }
}
