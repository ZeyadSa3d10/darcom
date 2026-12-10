using Domain.Enums;

namespace Domain.Rules;

/// <summary>State machine for purchase / booking requests (website.md #19).</summary>
public static class RequestRules
{
    private static readonly Dictionary<RequestStatus, RequestStatus[]> Transitions = new()
    {
        [RequestStatus.Pending] = new[] { RequestStatus.UnderReview, RequestStatus.Contacted, RequestStatus.Cancelled },
        [RequestStatus.UnderReview] = new[] { RequestStatus.Contacted, RequestStatus.Negotiation, RequestStatus.Approved, RequestStatus.Rejected, RequestStatus.Cancelled },
        [RequestStatus.Contacted] = new[] { RequestStatus.Negotiation, RequestStatus.Approved, RequestStatus.Rejected, RequestStatus.Cancelled },
        [RequestStatus.Negotiation] = new[] { RequestStatus.Approved, RequestStatus.Rejected, RequestStatus.Cancelled },
        [RequestStatus.Approved] = new[] { RequestStatus.Completed, RequestStatus.Cancelled },
        [RequestStatus.Rejected] = Array.Empty<RequestStatus>(),
        [RequestStatus.Completed] = Array.Empty<RequestStatus>(),
        [RequestStatus.Cancelled] = Array.Empty<RequestStatus>()
    };

    public static bool CanTransition(RequestStatus from, RequestStatus to)
        => Transitions.TryGetValue(from, out var allowed) && allowed.Contains(to);

    /// <summary>An "active" request blocks duplicate submissions for the same buyer + property.</summary>
    public static bool IsActive(RequestStatus status)
        => status is RequestStatus.Pending
            or RequestStatus.UnderReview
            or RequestStatus.Contacted
            or RequestStatus.Negotiation;

    /// <summary>
    /// Requirement 9 date-overlap logic: Existing.StartDate < Requested.EndDate && Existing.EndDate > Requested.StartDate
    /// </summary>
    public static bool HasDateOverlap(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        => startA < endB && endA > startB;

    /// <summary>Valid CRM workflow statuses for client property requirement leads.</summary>
    public static readonly IReadOnlyList<RequestStatus> LeadStatuses =
    [
        RequestStatus.Pending,
        RequestStatus.Contacted,
        RequestStatus.Qualified,
        RequestStatus.Closed,
        RequestStatus.Rejected
    ];

    public const string LeadStatusValidationMessage =
        "Status must be one of: Pending, Contacted, Qualified, Closed, Rejected.";

    /// <summary>Parses a Lead status name against the supported CRM lead statuses (rejects blanks and numeric values).</summary>
    public static bool TryParseLeadStatus(string? raw, out RequestStatus status)
        => TryParseEnumName(raw, out status) && LeadStatuses.Contains(status);

    /// <summary>Parses a standard purchase/booking RequestStatus name (excludes Lead-only Qualified/Closed).</summary>
    public static bool TryParseStandardRequestStatus(string? raw, out RequestStatus status)
        => TryParseEnumName(raw, out status)
            && status is not (RequestStatus.Qualified or RequestStatus.Closed);

    private static bool TryParseEnumName(string? raw, out RequestStatus status)
    {
        status = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var normalized = raw.Replace(" ", "");
        // Guard against numeric inputs like "99" or "2" bypassing enum name checks in Enum.TryParse.
        if (normalized.Length == 0 || !char.IsLetter(normalized[0])) return false;
        return Enum.TryParse(normalized, true, out status) && Enum.IsDefined(status);
    }
}
