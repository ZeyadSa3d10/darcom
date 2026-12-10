using Application.Common;
using Application.DTOs;
using Application.Stores;
using Domain.Entities;
using Domain.Enums;
using Domain.Rules;
using Microsoft.Extensions.Options;

namespace Application.Services;

public interface IRequestService
{
    // Purchase
    Task<ServiceResult<PurchaseRequestDto>> CreatePurchaseAsync(int buyerId, CreatePurchaseRequest request, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PurchaseRequestDto>>> MyPurchasesAsync(int buyerId, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PurchaseRequestDto>>> AllPurchasesAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PurchaseRequestDto>> GetPurchaseByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<PurchaseRequestDto>> SetPurchaseStatusAsync(int adminId, int id, UpdateRequestStatusRequest request, string? ipAddress, CancellationToken ct = default);

    // Booking (Rentals - Requirement 9)
    Task<ServiceResult<BookingRequestDto>> CreateBookingAsync(int renterId, CreateBookingRequest request, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<BookingRequestDto>>> MyBookingsAsync(int renterId, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<BookingRequestDto>>> AllBookingsAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<BookingRequestDto>> GetBookingByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<BookingAvailabilityDto>> CheckBookingAvailabilityAsync(int bookingRequestId, CancellationToken ct = default);
    Task<ServiceResult<List<AvailableRentalDateDto>>> GetNearestAvailableRentalDatesAsync(int bookingRequestId, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PropertyListDto>>> SearchAlternativeRentalsAsync(
        int bookingRequestId, int? villageId, int? propertyTypeId, int? bedrooms, int page, int pageSize,
        CancellationToken ct = default);
    Task<ServiceResult<BookingRequestDto>> SetBookingStatusAsync(int adminId, int id, UpdateRequestStatusRequest request, string? ipAddress, CancellationToken ct = default);

    // Broker Workflows (Requirements 7 & 8)
    Task<ServiceResult<BrokerDashboardDto>> GetBrokerDashboardAsync(int brokerUserId, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PropertyListDto>>> GetBrokerPropertiesAsync(int brokerUserId, string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PropertyDetailsDto>> SubmitBrokerPropertyAsync(int brokerUserId, BrokerPropertySubmissionRequest request, CancellationToken ct = default);
    Task<ServiceResult<BrokerPropertySubmissionDto>> SubmitBrokerUnitAsync(int brokerUserId, BrokerPropertySubmissionCreateDto request, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<BrokerPropertySubmissionDto>>> MyBrokerSubmissionsAsync(int brokerUserId, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<BrokerPropertySubmissionDto>>> AllBrokerSubmissionsAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<BrokerPropertySubmissionDto>> SetBrokerSubmissionStatusAsync(int adminId, int id, UpdateBrokerSubmissionStatusRequest request, CancellationToken ct = default);
    Task<ServiceResult<BrokerProfileDto>> RegisterBrokerAsync(int userId, RegisterBrokerRequest request, CancellationToken ct = default);
    Task<ServiceResult<BrokerProfileDto>> GetMyBrokerProfileAsync(int userId, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<BrokerProfileDto>>> AllBrokersAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<BrokerProfileDto>> SetBrokerStatusAsync(int adminId, int brokerProfileId, SetBrokerStatusRequest request, CancellationToken ct = default);
    Task<ServiceResult<BrokerPropertyRequestDto>> CreateBrokerRequestAsync(int brokerUserId, CreateBrokerPropertyRequest request, CancellationToken ct = default);
    Task<ServiceResult<BrokerPropertyRequestDto>> CreateBrokerPropertyRequestAsync(int brokerUserId, BrokerPropertyRequestCreateDto request, CancellationToken ct = default);
    Task<ServiceResult<PropertyRequirementDto>> CreateBrokerRequirementAsync(int brokerUserId, BrokerRequirementCreateDto request, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<BrokerPropertyRequestDto>>> MyBrokerRequestsAsync(int brokerUserId, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<BrokerPropertyRequestDto>>> AllBrokerRequestsAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<BrokerPropertyRequestDto>> SetBrokerRequestStatusAsync(int adminId, int id, UpdateRequestStatusRequest request, CancellationToken ct = default);

    // Customer Property Requirements (Requirement 10)
    Task<ServiceResult<PropertyRequirementDto>> CreateRequirementAsync(int? userId, CreatePropertyRequirementRequest request, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PropertyRequirementDto>>> MyRequirementsAsync(int userId, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PropertyRequirementDto>>> AllRequirementsAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PropertyRequirementDto>> SetRequirementStatusAsync(int adminId, int id, UpdateRequirementStatusRequest request, CancellationToken ct = default);

    // User Property Listing Requests ("اعرض عقارك")
    Task<ServiceResult<PropertyListingRequestDto>> CreateListingRequestAsync(int userId, CreatePropertyListingRequest request, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PropertyListingRequestDto>>> MyListingRequestsAsync(int userId, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PagedResult<PropertyListingRequestDto>>> AllListingRequestsAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceResult<PropertyListingRequestDto>> GetListingRequestByIdAsync(int id, int? currentUserId, bool isAdmin, CancellationToken ct = default);
    Task<ServiceResult<PropertyListingRequestDto>> SetListingRequestStatusAsync(int adminId, int id, UpdateListingRequestStatusRequest request, CancellationToken ct = default);
}

public sealed class RequestService : IRequestService
{
    private readonly IRequestStore _store;
    private readonly IPropertyStore _properties;
    private readonly IEngagementStore _engagement;
    private readonly IAuditWriter _audit;
    private readonly RentalAvailabilityOptions _rentalOptions;

    public RequestService(IRequestStore store, IPropertyStore properties, IEngagementStore engagement, IAuditWriter audit,
        IOptions<RentalAvailabilityOptions>? rentalOptions = null)
    {
        _store = store;
        _properties = properties;
        _engagement = engagement;
        _audit = audit;
        _rentalOptions = rentalOptions?.Value ?? new RentalAvailabilityOptions();
    }

    // -------------------------------------------------------------
    // Purchase Requests
    // -------------------------------------------------------------

    public async Task<ServiceResult<PurchaseRequestDto>> CreatePurchaseAsync(int buyerId, CreatePurchaseRequest request, CancellationToken ct = default)
    {
        PurchaseRequest entity = null!;
        await _store.ExecuteInTransactionAsync(async () =>
        {
            var property = await _store.GetPropertyAsync(request.PropertyId, ct);
            if (property is null)
                throw new RequestFailure(404, "Property not found.");
            if (property.Purpose == PropertyPurpose.Rent)
                throw new RequestFailure(422, "This property is for rent. Use a rental request instead.",
                    new() { new("This property is for rent.", "propertyId") });
            if (!PropertyRules.CanAcceptPurchaseRequest(property.Status))
                throw new RequestFailure(422, $"This property is {property.Status} and is no longer available.",
                    new() { new("Property is no longer available.", "propertyId") });
            if (await _store.HasActivePurchaseAsync(request.PropertyId, buyerId, ct))
                throw new RequestFailure(409, "You already have an active request for this property.",
                    new() { new("Duplicate request.", "propertyId") });

            entity = new PurchaseRequest
            {
                PropertyId = request.PropertyId,
                BuyerId = buyerId,
                Status = RequestStatus.Pending,
                RequestNumber = "PENDING",
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim().ToLowerInvariant(),
                Phone = request.Phone.Trim(),
                WhatsAppNumber = string.IsNullOrWhiteSpace(request.WhatsAppNumber) ? null : request.WhatsAppNumber.Trim(),
                Country = request.Country,
                City = request.City,
                NationalId = request.NationalId,
                PreferredContact = request.PreferredContact,
                Address = request.Address,
                Notes = request.Notes,
                PaymentMethod = request.PaymentMethod,
                FinancingRequired = request.FinancingRequired,
                PreferredAppointment = request.PreferredAppointment,
                Timeline = request.Timeline
            };
            await _store.AddPurchaseAsync(entity, ct);
            await _store.SyncUserContactAsync(buyerId, entity.Phone, entity.WhatsAppNumber, ct);
            await _store.SaveChangesAsync(ct);
            entity.RequestNumber = $"PR-{DateTime.UtcNow:yyyy}-{entity.Id:D6}";
            await _store.SaveChangesAsync(ct);
        }, ct);

        foreach (var adminId in await _store.GetAdminUserIdsAsync(ct))
            await _engagement.AddNotificationAsync(adminId, "New purchase request",
                $"{request.FullName} requested {entity.Property?.Title ?? $"property #{entity.PropertyId}"} ({entity.RequestNumber}).",
                "purchase-request", ct);
        await _engagement.SaveChangesAsync(ct);
        await _audit.LogAsync(buyerId, "purchase-request.created", "PurchaseRequest",
            entity.Id.ToString(), null, entity.RequestNumber, null, ct);

        var dto = await _store.GetPurchaseDtoAsync(entity.Id, ct, includeAdminFields: false);
        return ServiceResult<PurchaseRequestDto>.Created(dto!,
            "Your request has been submitted. Our team will contact you shortly — this is not a completed purchase.");
    }
    public async Task<ServiceResult<PagedResult<PurchaseRequestDto>>> MyPurchasesAsync(int buyerId, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<PurchaseRequestDto>>.Ok(
            await _store.GetMyPurchasesAsync(buyerId, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<PagedResult<PurchaseRequestDto>>> AllPurchasesAsync(string? status, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<PurchaseRequestDto>>.Ok(
            await _store.GetAllPurchasesAsync(status, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<PurchaseRequestDto>> GetPurchaseByIdAsync(int id, CancellationToken ct = default)
    {
        var dto = await _store.GetPurchaseDtoAsync(id, ct, includeAdminFields: true);
        return dto is null
            ? ServiceResult<PurchaseRequestDto>.NotFound("Purchase request not found.")
            : ServiceResult<PurchaseRequestDto>.Ok(dto);
    }

    public async Task<ServiceResult<PurchaseRequestDto>> SetPurchaseStatusAsync(int adminId, int id, UpdateRequestStatusRequest request, string? ipAddress, CancellationToken ct = default)
    {
        var entity = await _store.GetPurchaseAsync(id, ct);
        if (entity is null)
            return ServiceResult<PurchaseRequestDto>.NotFound("Request not found.");

        var next = Enum.Parse<RequestStatus>(request.Status.Replace(" ", ""), true);
        if (!RequestRules.CanTransition(entity.Status, next))
            return ServiceResult<PurchaseRequestDto>.Fail(
                $"Cannot move request from {entity.Status} to {next}.", 422,
                new() { new("Illegal status transition.", "status") });

        var old = entity.Status;
        entity.Status = next;
        entity.AdminNotes = request.AdminNotes;
        entity.UpdatedAt = DateTime.UtcNow;
        await _store.SaveChangesAsync(ct);

        await _engagement.AddNotificationAsync(entity.BuyerId, $"Request {entity.RequestNumber}: {next}",
            $"Your request for {entity.Property?.Title ?? "the property"} is now {next}.", "request-status", ct);
        await _engagement.SaveChangesAsync(ct);
        await _audit.LogAsync(adminId, "purchase-request.status", "PurchaseRequest",
            entity.Id.ToString(), old.ToString(), next.ToString(), ipAddress, ct);

        var dto = await _store.GetPurchaseDtoAsync(entity.Id, ct);
        return ServiceResult<PurchaseRequestDto>.Ok(dto!, $"Request {next.ToString().ToLowerInvariant()}.");
    }

    // -------------------------------------------------------------
    // Booking (Rental) Requests - Requirement 9
    // -------------------------------------------------------------

    public async Task<ServiceResult<BookingRequestDto>> CreateBookingAsync(int renterId, CreateBookingRequest request, CancellationToken ct = default)
    {
        BookingRequest entity = null!;
        await _store.ExecuteInTransactionAsync(async () =>
        {
            var property = await _store.GetPropertyAsync(request.PropertyId, ct);
            if (property is null)
                throw new RequestFailure(404, "Property not found.");
            if (property.Purpose != PropertyPurpose.Rent)
                throw new RequestFailure(422, "This property is not listed for rent.",
                    new() { new("Property is not for rent.", "propertyId") });
            if (!PropertyRules.CanAcceptRentalRequest(property.Status))
                throw new RequestFailure(422, $"This property is {property.Status} and is no longer available.",
                    new() { new("Property is no longer available.", "propertyId") });
            if (await _store.HasActiveBookingAsync(request.PropertyId, renterId, ct))
                throw new RequestFailure(409, "You already have an active rental request for this property.",
                    new() { new("Duplicate request.", "propertyId") });

            // Date validation & conflict check (Requirement 9)
            if (request.StartDate.HasValue && request.EndDate.HasValue)
            {
                if (request.StartDate.Value.Date < DateTime.UtcNow.Date)
                    throw new RequestFailure(422, "Start date cannot be in the past.",
                        new() { new("Start date cannot be in the past.", "startDate") });

                if (request.EndDate.Value <= request.StartDate.Value)
                    throw new RequestFailure(422, "End date must be after start date.",
                        new() { new("End date must be after start date.", "endDate") });

            }

            entity = new BookingRequest
            {
                PropertyId = request.PropertyId,
                RenterId = renterId,
                Status = RequestStatus.Pending,
                RequestNumber = "PENDING",
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim().ToLowerInvariant(),
                Phone = request.Phone.Trim(),
                WhatsAppNumber = string.IsNullOrWhiteSpace(request.WhatsAppNumber) ? null : request.WhatsAppNumber.Trim(),
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                Duration = request.Duration,
                Notes = request.Notes
            };
            await _store.AddBookingAsync(entity, ct);
            await _store.SyncUserContactAsync(renterId, entity.Phone, entity.WhatsAppNumber, ct);
            await _store.SaveChangesAsync(ct);
            entity.RequestNumber = $"BR-{DateTime.UtcNow:yyyy}-{entity.Id:D6}";
            await _store.SaveChangesAsync(ct);
        }, ct);

        foreach (var adminId in await _store.GetAdminUserIdsAsync(ct))
            await _engagement.AddNotificationAsync(adminId, "New rental request",
                $"{request.FullName} requested rental of {entity.Property?.Title ?? $"property #{entity.PropertyId}"} ({entity.RequestNumber}).",
                "booking-request", ct);
        await _engagement.AddNotificationAsync(renterId, "Rental request received",
            $"Your rental request {entity.RequestNumber} is awaiting Admin review. Dates are not reserved until the Admin confirms it.",
            "booking-request-received", ct);
        await _engagement.SaveChangesAsync(ct);
        await _audit.LogAsync(renterId, "booking-request.created", "BookingRequest",
            entity.Id.ToString(), null, entity.RequestNumber, null, ct);

        var dto = await _store.GetBookingDtoAsync(entity.Id, ct, includeAdminFields: false);
        return ServiceResult<BookingRequestDto>.Created(dto!,
            "Your rental request has been submitted. Our team will contact you shortly.");
    }

    public async Task<ServiceResult<PagedResult<BookingRequestDto>>> MyBookingsAsync(int renterId, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<BookingRequestDto>>.Ok(
            await _store.GetMyBookingsAsync(renterId, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<PagedResult<BookingRequestDto>>> AllBookingsAsync(string? status, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<BookingRequestDto>>.Ok(
            await _store.GetAllBookingsAsync(status, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<BookingRequestDto>> GetBookingByIdAsync(int id, CancellationToken ct = default)
    {
        var dto = await _store.GetBookingDtoAsync(id, ct, includeAdminFields: true);
        if (dto is null)
            return ServiceResult<BookingRequestDto>.NotFound("Rental request not found.");
        return ServiceResult<BookingRequestDto>.Ok(dto);
    }

    public async Task<ServiceResult<BookingAvailabilityDto>> CheckBookingAvailabilityAsync(
        int bookingRequestId, CancellationToken ct = default)
    {
        var booking = await _store.GetBookingDtoAsync(bookingRequestId, ct, includeAdminFields: true);
        if (booking is null)
            return ServiceResult<BookingAvailabilityDto>.NotFound("Rental request not found.");
        if (!booking.StartDate.HasValue || !booking.EndDate.HasValue
            || booking.EndDate.Value <= booking.StartDate.Value)
            return ServiceResult<BookingAvailabilityDto>.Fail("The rental request has no valid check-in/check-out range.", 422);

        var periods = await _store.GetRentalPeriodsForPropertyAsync(booking.Property.Id, ct);
        var conflict = periods.FirstOrDefault(period =>
            period.StartDate < booking.EndDate.Value && period.EndDate > booking.StartDate.Value);
        return ServiceResult<BookingAvailabilityDto>.Ok(new BookingAvailabilityDto(
            booking.Id, booking.Property.Id, booking.Property.Title, booking.StartDate.Value,
            booking.EndDate.Value, conflict is null,
            conflict is null ? null : new BookingConflictDto(
                booking.StartDate.Value, booking.EndDate.Value, conflict.StartDate, conflict.EndDate,
                conflict.BookingRequestId.HasValue ? "Confirmed" : "Blocked")));
    }

    public async Task<ServiceResult<List<AvailableRentalDateDto>>> GetNearestAvailableRentalDatesAsync(
        int bookingRequestId, CancellationToken ct = default)
    {
        var booking = await _store.GetBookingDtoAsync(bookingRequestId, ct, includeAdminFields: true);
        if (booking is null)
            return ServiceResult<List<AvailableRentalDateDto>>.NotFound("Rental request not found.");
        if (!booking.StartDate.HasValue || !booking.EndDate.HasValue
            || booking.EndDate.Value <= booking.StartDate.Value)
            return ServiceResult<List<AvailableRentalDateDto>>.Fail("The rental request has no valid check-in/check-out range.", 422);

        var periods = await _store.GetRentalPeriodsForPropertyAsync(booking.Property.Id, ct);
        return ServiceResult<List<AvailableRentalDateDto>>.Ok(
            FindNearestAvailableRentalDates(booking.StartDate.Value, booking.EndDate.Value, periods));
    }

    public async Task<ServiceResult<PagedResult<PropertyListDto>>> SearchAlternativeRentalsAsync(
        int bookingRequestId, int? villageId, int? propertyTypeId, int? bedrooms,
        int page, int pageSize, CancellationToken ct = default)
    {
        var booking = await _store.GetBookingDtoAsync(bookingRequestId, ct, includeAdminFields: true);
        if (booking is null)
            return ServiceResult<PagedResult<PropertyListDto>>.NotFound("Rental request not found.");
        if (!booking.StartDate.HasValue || !booking.EndDate.HasValue
            || booking.EndDate.Value <= booking.StartDate.Value)
            return ServiceResult<PagedResult<PropertyListDto>>.Fail("The rental request has no valid date range.", 422);

        var query = new PropertyQuery
        {
            Purpose = "Rent",
            StartDate = booking.StartDate.Value,
            EndDate = booking.EndDate.Value,
            VillageId = villageId,
            PropertyTypeId = propertyTypeId,
            Bedrooms = bedrooms,
            ExactBedrooms = bedrooms.HasValue,
            ExcludePropertyId = booking.Property.Id,
            Page = Math.Max(1, page),
            PageSize = Math.Clamp(pageSize, 1, 50),
            Sort = "price_asc"
        };
        return ServiceResult<PagedResult<PropertyListDto>>.Ok(
            await _properties.SearchAsync(query, includeAllStatuses: false, ct));
    }

    private List<AvailableRentalDateDto> FindNearestAvailableRentalDates(
        DateTime requestedStart, DateTime requestedEnd, IReadOnlyCollection<RentalPeriod> periods)
    {
        var horizonDays = Math.Clamp(_rentalOptions.SuggestionHorizonDays, 30, 730);
        var suggestionCount = Math.Clamp(_rentalOptions.MaxDateSuggestions, 1, 10);
        var today = DateTime.UtcNow.Date;
        var duration = Math.Max(1, (requestedEnd.Date - requestedStart.Date).Days);
        var lastStart = today.AddDays(horizonDays - duration);
        if (lastStart < today) return new();

        var candidates = new List<(DateTime Start, DateTime End, int Distance)>();
        for (var start = today; start <= lastStart; start = start.AddDays(1))
        {
            var end = start.AddDays(duration);
            if (periods.Any(period => period.StartDate < end && period.EndDate > start))
                continue;
            candidates.Add((start, end, Math.Abs((start - requestedStart.Date).Days)));
        }

        return candidates
            .OrderBy(candidate => candidate.Distance)
            .ThenBy(candidate => candidate.Start)
            .Take(suggestionCount)
            .OrderBy(candidate => candidate.Start)
            .Select(candidate => new AvailableRentalDateDto(candidate.Start, candidate.End))
            .ToList();
    }

    public async Task<ServiceResult<BookingRequestDto>> SetBookingStatusAsync(int adminId, int id, UpdateRequestStatusRequest request, string? ipAddress, CancellationToken ct = default)
    {
        var next = Enum.Parse<RequestStatus>(request.Status.Replace(" ", ""), true);
        BookingRequest? entity = null;
        var old = RequestStatus.Pending;
        var confirmationPropertyId = 0;
        DateTime? confirmationStart = null;
        DateTime? confirmationEnd = null;

        try
        {
            await _store.ExecuteInTransactionAsync(async () =>
            {
                // The request, shared availability token, and conflict query are all read
                // after the transaction starts, so each confirmation checks current state.
                entity = await _store.GetBookingAsync(id, ct);
                if (entity is null)
                    throw new RequestFailure(404, "Request not found.");
                if (!RequestRules.CanTransition(entity.Status, next))
                    throw new RequestFailure(422, $"Cannot move request from {entity.Status} to {next}.",
                        new() { new("Illegal status transition.", "status") });

                old = entity.Status;
                var hasConfirmationOverride = request.ConfirmedPropertyId.HasValue
                    || request.ConfirmedStartDate.HasValue
                    || request.ConfirmedEndDate.HasValue;
                if (hasConfirmationOverride && next != RequestStatus.Approved)
                    throw new RequestFailure(422, "Confirmed property and dates can only be supplied when approving a rental request.");
                if (hasConfirmationOverride && (!request.ConfirmedPropertyId.HasValue
                    || !request.ConfirmedStartDate.HasValue || !request.ConfirmedEndDate.HasValue))
                    throw new RequestFailure(422, "A confirmed property, check-in, and check-out must be supplied together.");

                confirmationPropertyId = request.ConfirmedPropertyId ?? entity.PropertyId;
                confirmationStart = request.ConfirmedStartDate ?? entity.StartDate;
                confirmationEnd = request.ConfirmedEndDate ?? entity.EndDate;

                // Confirming a booking reservation creates a confirmed RentalPeriod
                if (next == RequestStatus.Approved && entity.Status != RequestStatus.Approved)
                {
                    if (!confirmationStart.HasValue || !confirmationEnd.HasValue
                        || confirmationEnd.Value <= confirmationStart.Value)
                        throw new RequestFailure(422, "A valid check-in and check-out date range is required before confirming a rental.",
                            new() { new("Valid rental dates are required.", "dates") });

                    var confirmationProperty = await _store.GetPropertyAsync(confirmationPropertyId, ct);
                    if (confirmationProperty is null || confirmationProperty.Purpose != PropertyPurpose.Rent
                        || !PropertyRules.CanAcceptRentalRequest(confirmationProperty.Status))
                        throw new RequestFailure(409, "This chalet is no longer eligible for rental confirmation.");

                    // Half-open range: existing start < requested end && existing end > requested start.
                    if (await _store.HasOverlappingRentalPeriodAsync(confirmationPropertyId,
                        confirmationStart.Value, confirmationEnd.Value, null, ct))
                    {
                        throw new RequestFailure(409, "Cannot confirm: this property has an overlapping active rental reservation.",
                            new() { new("Property has an overlapping active reservation for these dates.", "status") });
                    }

                    var confirmedReservation = new RentalPeriod
                    {
                        PropertyId = confirmationPropertyId,
                        BookingRequestId = entity.Id,
                        StartDate = confirmationStart.Value,
                        EndDate = confirmationEnd.Value,
                        RenterName = entity.FullName,
                        RenterPhone = entity.Phone,
                        Notes = $"Confirmed from {entity.RequestNumber}"
                    };
                    await _store.AddRentalPeriodAsync(confirmedReservation, ct);
                }
                else if (entity.Status == RequestStatus.Approved && next != RequestStatus.Approved)
                {
                    // Release the confirmed period immediately so the property becomes available again
                    await _properties.RemoveRentalPeriodByBookingIdAsync(entity.Id, ct);
                }

                entity.Status = next;
                entity.AdminNotes = request.AdminNotes;
                entity.UpdatedAt = DateTime.UtcNow;
                await _store.SaveChangesAsync(ct);
            }, ct);
        }
        catch (RequestFailure rf)
        {
            if (rf.StatusCode == 409 && confirmationStart.HasValue && confirmationEnd.HasValue)
            {
                // The transaction has rolled back. Re-read the current reservations so the
                // Admin receives current conflict dates after a stale availability token.
                var currentPeriods = await _store.GetRentalPeriodsForPropertyAsync(confirmationPropertyId, ct);
                var conflict = currentPeriods.FirstOrDefault(period =>
                    period.StartDate < confirmationEnd.Value && period.EndDate > confirmationStart.Value);
                if (conflict is not null)
                {
                    var conflictMessage = $"Cannot confirm this rental. An active reservation overlaps {conflict.StartDate:yyyy-MM-dd} to {conflict.EndDate:yyyy-MM-dd}.";
                    return ServiceResult<BookingRequestDto>.Conflict(conflictMessage,
                        new() { new(conflictMessage, "dates") });
                }
            }
            if (rf.StatusCode == 404)
                return ServiceResult<BookingRequestDto>.NotFound(rf.Message);
            return ServiceResult<BookingRequestDto>.Fail(rf.Message, rf.StatusCode, rf.Errors);
        }

        if (entity is null)
            return ServiceResult<BookingRequestDto>.NotFound("Request not found.");
        await _engagement.AddNotificationAsync(entity.RenterId, $"Request {entity.RequestNumber}: {next}",
            $"Your rental request {entity.RequestNumber} is now {next}.", "request-status", ct);
        await _engagement.SaveChangesAsync(ct);
        await _audit.LogAsync(adminId, "booking-request.status", "BookingRequest",
            entity.Id.ToString(), old.ToString(), next.ToString(), ipAddress, ct);

        var dto = await _store.GetBookingDtoAsync(entity.Id, ct);
        return ServiceResult<BookingRequestDto>.Ok(dto!, $"Request {next.ToString().ToLowerInvariant()}.");
    }

    // -------------------------------------------------------------
    // Broker Workflows (Requirements 7 & 8)
    // -------------------------------------------------------------

    public async Task<ServiceResult<BrokerDashboardDto>> GetBrokerDashboardAsync(int brokerUserId, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileByUserIdAsync(brokerUserId, ct);
        var profileDto = profile is null ? null : await _store.GetBrokerProfileDtoAsync(profile.Id, ct);
        var (total, pending, approved, rejected) = await _properties.GetBrokerPropertyCountsAsync(brokerUserId, ct);
        var clientRequests = await _store.GetBrokerClientRequestsCountAsync(brokerUserId, ct);
        var pendingSubmissions = await _store.GetBrokerSubmissionsCountAsync(brokerUserId, "Pending", ct);
        var requirementsCount = await _store.GetBrokerRequirementsCountAsync(brokerUserId, ct);

        return ServiceResult<BrokerDashboardDto>.Ok(new BrokerDashboardDto(
            profileDto, total, pending, approved, rejected, clientRequests, pendingSubmissions, requirementsCount));
    }

    public async Task<ServiceResult<PagedResult<PropertyListDto>>> GetBrokerPropertiesAsync(int brokerUserId, string? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var result = await _properties.GetBrokerPropertiesAsync(brokerUserId, status, page, pageSize, ct);
        return ServiceResult<PagedResult<PropertyListDto>>.Ok(result);
    }

    public async Task<ServiceResult<PropertyDetailsDto>> SubmitBrokerPropertyAsync(int brokerUserId, BrokerPropertySubmissionRequest request, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileByUserIdAsync(brokerUserId, ct);
        if (profile is null || profile.Status != BrokerStatus.Approved)
            return ServiceResult<PropertyDetailsDto>.Fail("Only approved brokers can submit properties for review.", 403);

        if (!await _properties.PropertyTypeExistsAsync(request.PropertyTypeId, ct))
            return ServiceResult<PropertyDetailsDto>.Fail("Property type not found.", 422,
                new() { new("Property type not found.", "propertyTypeId") });

        if (request.VillageId > 0)
        {
            if (!await _properties.VillageExistsAsync(request.VillageId, ct))
                return ServiceResult<PropertyDetailsDto>.Fail("Village not found.", 422,
                    new() { new("Village not found.", "villageId") });

            if (request.ZoneId.HasValue && !await _properties.ZoneBelongsToVillageAsync(request.ZoneId.Value, request.VillageId, ct))
                return ServiceResult<PropertyDetailsDto>.Fail("The selected zone does not belong to the selected village.", 422,
                    new() { new("The selected zone does not belong to the selected village.", "zoneId") });
        }

        var slug = SlugHelper.UniqueSlug(SlugHelper.GenerateSlug(request.Title),
            s => _properties.SlugExistsAsync(s).GetAwaiter().GetResult());

        string reference;
        var rnd = new Random();
        do { reference = $"DAR-{rnd.Next(100000, 999999)}"; }
        while (await _properties.ReferenceExistsAsync(reference, ct));

        var property = new Property
        {
            Title = request.Title.Trim(),
            Slug = slug,
            ReferenceNumber = reference,
            Description = request.Description?.Trim(),
            PropertyTypeId = request.PropertyTypeId,
            Status = PropertyStatus.PendingReview, // Submissions by broker start in PendingReview for admin review!
            Purpose = Enum.Parse<PropertyPurpose>(request.Purpose, true),
            Price = request.Price,
            Currency = "EGP",
            Area = request.Area,
            Bedrooms = request.Bedrooms,
            Bathrooms = request.Bathrooms,
            Floor = request.Floor,
            TotalFloors = request.TotalFloors,
            BuiltYear = request.BuiltYear,
            FurnishedStatus = request.FurnishedStatus,
            FinishingStatus = request.FinishingStatus,
            Parking = request.Parking,
            Garden = request.Garden,
            Pool = request.Pool,
            SeaView = request.SeaView,
            BeachAccess = request.BeachAccess,
            VillageId = request.VillageId > 0 ? request.VillageId : 1,
            ZoneId = request.ZoneId,
            BuildingNumber = request.BuildingNumber,
            LocationId = request.LocationId,
            Address = request.Address,
            Developer = request.Developer,
            CreatedByUserId = brokerUserId, // Tracks the broker who submitted it
            OwnerId = request.OwnerId // Optional per user requirement!
        };

        await _properties.AddAsync(property, ct);
        await _properties.SaveChangesAsync(ct);

        if (request.Images != null)
        {
            foreach (var img in request.Images)
            {
                if (!string.IsNullOrWhiteSpace(img.Url))
                    await _properties.AttachImageAsync(property.Id, img.Url.Trim(), img.AltText, ct);
            }
        }

        if (request.Videos != null)
        {
            foreach (var vid in request.Videos)
            {
                if (!string.IsNullOrWhiteSpace(vid.Url))
                    await _properties.AttachVideoAsync(property.Id, vid.Url.Trim(), vid.Type, ct);
            }
        }

        if (request.Features != null && request.Features.Count > 0)
        {
            await _properties.SetFeaturesAsync(property.Id,
                request.Features.Where(f => !string.IsNullOrWhiteSpace(f.Title))
                    .Select(f => (f.Title.Trim(), f.Value)).ToList(), ct);
        }

        if (request.AmenityIds != null && request.AmenityIds.Count > 0)
        {
            await _properties.SetAmenitiesAsync(property.Id, request.AmenityIds.Distinct().ToList(), ct);
        }

        await _properties.SaveChangesAsync(ct);

        foreach (var adminId in await _store.GetAdminUserIdsAsync(ct))
        {
            await _engagement.AddNotificationAsync(adminId, "Broker chalet pending review",
                $"{property.Title} ({property.ReferenceNumber}) was submitted by broker {profile.AgencyName} for review.", "property-approved", ct);
        }
        await _engagement.SaveChangesAsync(ct);

        await _audit.LogAsync(brokerUserId, "broker.property.submitted", "Property",
            property.Id.ToString(), null, "PendingReview", null, ct);

        var details = await _properties.GetDetailsAsync(property.Id, true, ct);
        return ServiceResult<PropertyDetailsDto>.Created(details!, "Property submitted for company review.");
    }

    public async Task<ServiceResult<BrokerProfileDto>> RegisterBrokerAsync(int userId, RegisterBrokerRequest request, CancellationToken ct = default)
    {
        var existing = await _store.GetBrokerProfileByUserIdAsync(userId, ct);
        if (existing is not null)
            return ServiceResult<BrokerProfileDto>.Fail("A broker profile already exists for this account.", 409);

        var profile = new BrokerProfile
        {
            UserId = userId,
            AgencyName = request.AgencyName.Trim(),
            LicenseNumber = request.LicenseNumber.Trim(),
            NationalId = request.NationalId?.Trim(),
            DocumentUrl = request.DocumentUrl?.Trim(),
            Status = BrokerStatus.Pending // Broker remains pending until approved by admin (Req 7)
        };

        await _store.AddBrokerProfileAsync(profile, ct);
        await _store.SaveChangesAsync(ct);

        var dto = await _store.GetBrokerProfileDtoAsync(profile.Id, ct);
        return ServiceResult<BrokerProfileDto>.Created(dto!, "Broker registration submitted. Access is pending admin approval.");
    }

    public async Task<ServiceResult<BrokerProfileDto>> GetMyBrokerProfileAsync(int userId, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileByUserIdAsync(userId, ct);
        if (profile is null)
            return ServiceResult<BrokerProfileDto>.NotFound("No broker profile found for this account.");

        var dto = await _store.GetBrokerProfileDtoAsync(profile.Id, ct);
        return ServiceResult<BrokerProfileDto>.Ok(dto!);
    }

    public async Task<ServiceResult<PagedResult<BrokerProfileDto>>> AllBrokersAsync(string? status, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<BrokerProfileDto>>.Ok(
            await _store.GetAllBrokersAsync(status, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<BrokerProfileDto>> SetBrokerStatusAsync(int adminId, int brokerProfileId, SetBrokerStatusRequest request, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileAsync(brokerProfileId, ct);
        if (profile is null)
            return ServiceResult<BrokerProfileDto>.NotFound("Broker profile not found.");

        if (!Enum.TryParse<BrokerStatus>(request.Status.Replace(" ", ""), true, out var nextStatus))
            return ServiceResult<BrokerProfileDto>.Fail("Invalid broker status.", 422);

        profile.Status = nextStatus;
        profile.AdminNotes = request.AdminNotes;
        if (nextStatus == BrokerStatus.Approved)
            profile.ApprovedAt = DateTime.UtcNow;
        profile.UpdatedAt = DateTime.UtcNow;

        await _store.SaveChangesAsync(ct);
        await _engagement.AddNotificationAsync(profile.UserId, "Broker Profile Status",
            $"Your broker profile status is now: {nextStatus}.", "broker-status", ct);
        await _engagement.SaveChangesAsync(ct);

        var dto = await _store.GetBrokerProfileDtoAsync(profile.Id, ct);
        return ServiceResult<BrokerProfileDto>.Ok(dto!, $"Broker status updated to {nextStatus}.");
    }

    public async Task<ServiceResult<BrokerPropertyRequestDto>> CreateBrokerRequestAsync(int brokerUserId, CreateBrokerPropertyRequest request, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileByUserIdAsync(brokerUserId, ct);
        if (profile is null || profile.Status != BrokerStatus.Approved)
            return ServiceResult<BrokerPropertyRequestDto>.Fail("Only approved brokers can submit client requests.", 403);

        var property = await _store.GetPropertyAsync(request.PropertyId, ct);
        if (property is null)
            return ServiceResult<BrokerPropertyRequestDto>.NotFound("Property not found.");

        var purpose = Enum.Parse<PropertyPurpose>(request.Purpose, true);

        // Date validation for rental requests
        if (purpose == PropertyPurpose.Rent && request.StartDate.HasValue && request.EndDate.HasValue)
        {
            if (request.EndDate.Value <= request.StartDate.Value)
                return ServiceResult<BrokerPropertyRequestDto>.Fail("End date must be after start date.", 422);

            if (await _store.HasOverlappingRentalPeriodAsync(request.PropertyId, request.StartDate.Value, request.EndDate.Value, null, ct))
                return ServiceResult<BrokerPropertyRequestDto>.Fail("Property already has a confirmed rental reservation for these dates.", 409);
        }

        var brokerRequest = new BrokerPropertyRequest
        {
            BrokerId = brokerUserId,
            PropertyId = request.PropertyId,
            ClientName = request.ClientName.Trim(),
            ClientPhone = request.ClientPhone.Trim(),
            Purpose = purpose,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = RequestStatus.Pending,
            Notes = request.Notes?.Trim()
        };

        await _store.AddBrokerRequestAsync(brokerRequest, ct);
        await _store.SaveChangesAsync(ct);

        var dto = await _store.GetBrokerRequestDtoAsync(brokerRequest.Id, ct);
        return ServiceResult<BrokerPropertyRequestDto>.Created(dto!, "Broker request submitted successfully.");
    }

    public async Task<ServiceResult<PagedResult<BrokerPropertyRequestDto>>> MyBrokerRequestsAsync(int brokerUserId, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<BrokerPropertyRequestDto>>.Ok(
            await _store.GetBrokerRequestsAsync(brokerUserId, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<PagedResult<BrokerPropertyRequestDto>>> AllBrokerRequestsAsync(string? status, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<BrokerPropertyRequestDto>>.Ok(
            await _store.GetAllBrokerRequestsAsync(status, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<BrokerPropertyRequestDto>> SetBrokerRequestStatusAsync(int adminId, int id, UpdateRequestStatusRequest request, CancellationToken ct = default)
    {
        var entity = await _store.GetBrokerRequestAsync(id, ct);
        if (entity is null)
            return ServiceResult<BrokerPropertyRequestDto>.NotFound("Broker request not found.");

        var next = Enum.Parse<RequestStatus>(request.Status.Replace(" ", ""), true);
        if (!RequestRules.CanTransition(entity.Status, next))
            return ServiceResult<BrokerPropertyRequestDto>.Fail(
                $"Cannot move request from {entity.Status} to {next}.", 422);

        entity.Status = next;
        entity.UpdatedAt = DateTime.UtcNow;
        await _store.SaveChangesAsync(ct);

        var dto = await _store.GetBrokerRequestDtoAsync(entity.Id, ct);
        return ServiceResult<BrokerPropertyRequestDto>.Ok(dto!, $"Broker request status updated to {next}.");
    }

    public async Task<ServiceResult<BrokerPropertySubmissionDto>> SubmitBrokerUnitAsync(int brokerUserId, BrokerPropertySubmissionCreateDto request, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileByUserIdAsync(brokerUserId, ct);
        if (profile is null || profile.Status != BrokerStatus.Approved)
            return ServiceResult<BrokerPropertySubmissionDto>.Fail("فقط الوسطاء المعتمدون يمكنهم تقديم وحدات للمعاينة والنشر.", 403);

        if (request.Area <= 0)
            return ServiceResult<BrokerPropertySubmissionDto>.Fail("المساحة يجب أن تكون أكبر من صفر.", 422,
                new() { new("Area must be greater than zero.", "area") });

        if (string.IsNullOrWhiteSpace(request.UnitNumber))
            return ServiceResult<BrokerPropertySubmissionDto>.Fail("رقم الشاليه أو الوحدة مطلوب.", 422,
                new() { new("Unit number is required.", "unitNumber") });

        if (request.VillageId <= 0)
            return ServiceResult<BrokerPropertySubmissionDto>.Fail("القرية مطلوبة.", 422,
                new() { new("Village is required.", "villageId") });

        var submission = new BrokerPropertySubmission
        {
            BrokerId = brokerUserId,
            VillageId = request.VillageId,
            ZoneId = request.ZoneId > 0 ? request.ZoneId : null,
            Area = request.Area,
            UnitNumber = request.UnitNumber.Trim(),
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _store.AddBrokerSubmissionAsync(submission, ct);
        await _store.SaveChangesAsync(ct);

        var dto = await _store.GetBrokerSubmissionDtoAsync(submission.Id, ct);
        return ServiceResult<BrokerPropertySubmissionDto>.Created(dto!, "تم تسجيل بيانات الوحدة بنجاح. سيقوم فريق دركم بالتواصل معك لمعاينتها وتصويرها.");
    }

    public async Task<ServiceResult<PagedResult<BrokerPropertySubmissionDto>>> MyBrokerSubmissionsAsync(int brokerUserId, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<BrokerPropertySubmissionDto>>.Ok(
            await _store.GetBrokerSubmissionsAsync(brokerUserId, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<PagedResult<BrokerPropertySubmissionDto>>> AllBrokerSubmissionsAsync(string? status, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<BrokerPropertySubmissionDto>>.Ok(
            await _store.GetAllBrokerSubmissionsAsync(status, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<BrokerPropertySubmissionDto>> SetBrokerSubmissionStatusAsync(int adminId, int id, UpdateBrokerSubmissionStatusRequest request, CancellationToken ct = default)
    {
        var submission = await _store.GetBrokerSubmissionAsync(id, ct);
        if (submission is null)
            return ServiceResult<BrokerPropertySubmissionDto>.NotFound("Submission not found.");

        if (Enum.TryParse<RequestStatus>(request.Status.Replace(" ", ""), true, out var nextStatus))
        {
            submission.Status = nextStatus;
        }
        if (!string.IsNullOrWhiteSpace(request.AdminNotes))
        {
            submission.AdminNotes = request.AdminNotes.Trim();
        }
        submission.UpdatedAt = DateTime.UtcNow;
        await _store.SaveChangesAsync(ct);

        var dto = await _store.GetBrokerSubmissionDtoAsync(submission.Id, ct);
        return ServiceResult<BrokerPropertySubmissionDto>.Ok(dto!, $"Submission status updated to {submission.Status}.");
    }

    public async Task<ServiceResult<BrokerPropertyRequestDto>> CreateBrokerPropertyRequestAsync(int brokerUserId, BrokerPropertyRequestCreateDto request, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileByUserIdAsync(brokerUserId, ct);
        if (profile is null || profile.Status != BrokerStatus.Approved)
            return ServiceResult<BrokerPropertyRequestDto>.Fail("فقط الوسطاء المعتمدون يمكنهم تقديم طلبات على الوحدات.", 403);

        var property = await _store.GetPropertyAsync(request.PropertyId, ct);
        if (property is null)
            return ServiceResult<BrokerPropertyRequestDto>.NotFound("Property not found.");

        var purpose = Enum.Parse<PropertyPurpose>(request.Purpose, true);

        if (purpose == PropertyPurpose.Rent && request.StartDate.HasValue && request.EndDate.HasValue)
        {
            if (request.EndDate.Value <= request.StartDate.Value)
                return ServiceResult<BrokerPropertyRequestDto>.Fail("تاريخ النهاية يجب أن يكون بعد تاريخ البداية.", 422);

            if (await _store.HasOverlappingRentalPeriodAsync(request.PropertyId, request.StartDate.Value, request.EndDate.Value, null, ct))
                return ServiceResult<BrokerPropertyRequestDto>.Fail("الوحدة محجوزة بالفعل في هذه التواريخ.", 409);
        }

        var brokerRequest = new BrokerPropertyRequest
        {
            BrokerId = brokerUserId,
            PropertyId = request.PropertyId,
            ClientName = profile.User?.FullName ?? $"Broker #{brokerUserId}",
            ClientPhone = profile.User?.PhoneNumber ?? string.Empty,
            Purpose = purpose,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = RequestStatus.Pending,
            Notes = request.Notes?.Trim()
        };

        await _store.AddBrokerRequestAsync(brokerRequest, ct);
        await _store.SaveChangesAsync(ct);

        var dto = await _store.GetBrokerRequestDtoAsync(brokerRequest.Id, ct);
        return ServiceResult<BrokerPropertyRequestDto>.Created(dto!, "تم تقديم طلبك بنجاح. سيتواصل معك أحد مسؤولي دركم قريباً.");
    }

    public async Task<ServiceResult<PropertyRequirementDto>> CreateBrokerRequirementAsync(int brokerUserId, BrokerRequirementCreateDto request, CancellationToken ct = default)
    {
        var profile = await _store.GetBrokerProfileByUserIdAsync(brokerUserId, ct);
        if (profile is null || profile.Status != BrokerStatus.Approved)
            return ServiceResult<PropertyRequirementDto>.Fail("فقط الوسطاء المعتمدون يمكنهم تقديم طلبات بمواصفات خاصة.", 403);

        var purpose = Enum.Parse<PropertyPurpose>(request.Purpose, true);

        var requirement = new PropertyRequirement
        {
            UserId = brokerUserId,
            CustomerName = profile.User?.FullName ?? $"Broker #{brokerUserId}",
            CustomerEmail = profile.User?.Email ?? string.Empty,
            CustomerPhone = profile.User?.PhoneNumber ?? string.Empty,
            Purpose = purpose,
            PropertyTypeId = request.PropertyTypeId > 0 ? request.PropertyTypeId : null,
            VillageId = request.VillageId > 0 ? request.VillageId : null,
            ZoneId = request.ZoneId > 0 ? request.ZoneId : null,
            MinPrice = request.MinPrice,
            MaxPrice = request.MaxPrice,
            Area = request.Area,
            Bedrooms = request.Bedrooms,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Notes = request.Notes?.Trim(),
            Status = RequestStatus.Pending
        };

        await _store.AddPropertyRequirementAsync(requirement, ct);
        await _store.SaveChangesAsync(ct);

        var dto = await _store.GetPropertyRequirementDtoAsync(requirement.Id, ct);
        return ServiceResult<PropertyRequirementDto>.Created(dto!, "تم تسجيل طلبك بمواصفات خاصة بنجاح. سيتواصل معك فريق دركم فور توفر وحدة مطابقة.");
    }

    // -------------------------------------------------------------
    // Customer Property Requirements (Requirement 10)
    // -------------------------------------------------------------

    public async Task<ServiceResult<PropertyRequirementDto>> CreateRequirementAsync(int? userId, CreatePropertyRequirementRequest request, CancellationToken ct = default)
    {
        var purpose = Enum.Parse<PropertyPurpose>(request.Purpose, true);

        if (purpose == PropertyPurpose.Rent && request.StartDate.HasValue && request.EndDate.HasValue)
        {
            if (request.EndDate.Value <= request.StartDate.Value)
                return ServiceResult<PropertyRequirementDto>.Fail("End date must be after start date.", 422);
        }

        int? villageId = request.VillageId.HasValue && request.VillageId.Value > 0 ? request.VillageId.Value : null;
        string? manualVillageName = villageId.HasValue || string.IsNullOrWhiteSpace(request.ManualVillageName)
            ? null
            : request.ManualVillageName.Trim();

        if (villageId.HasValue && !await _store.VillageExistsAsync(villageId.Value, ct))
            return ServiceResult<PropertyRequirementDto>.Fail("Village not found.", 422,
                new() { new("Village not found.", "villageId") });

        int? zoneId = request.ZoneId.HasValue && request.ZoneId.Value > 0 ? request.ZoneId.Value : null;
        string? manualZoneName = zoneId.HasValue || string.IsNullOrWhiteSpace(request.ManualZoneName)
            ? null
            : request.ManualZoneName.Trim();

        if (zoneId.HasValue)
        {
            if (!villageId.HasValue || !await _store.ZoneBelongsToVillageAsync(zoneId.Value, villageId.Value, ct))
                return ServiceResult<PropertyRequirementDto>.Fail("Selected zone does not belong to the selected village.", 422,
                    new() { new("Selected zone does not belong to the selected village.", "zoneId") });
        }

        var req = new PropertyRequirement
        {
            UserId = userId,
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = request.CustomerEmail.Trim().ToLowerInvariant(),
            CustomerPhone = request.CustomerPhone.Trim(),
            WhatsAppNumber = string.IsNullOrWhiteSpace(request.WhatsAppNumber) ? null : request.WhatsAppNumber.Trim(),
            Purpose = purpose,
            PropertyTypeId = request.PropertyTypeId,
            VillageId = villageId,
            ZoneId = zoneId,
            ManualVillageName = manualVillageName,
            ManualZoneName = manualZoneName,
            MinPrice = request.MinPrice,
            MaxPrice = request.MaxPrice,
            Bedrooms = request.Bedrooms,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            DesiredAmenities = request.DesiredAmenities?.Trim(),
            Notes = request.Notes?.Trim(),
            Status = RequestStatus.Pending
        };

        await _store.AddPropertyRequirementAsync(req, ct);
        if (userId.HasValue && userId.Value > 0)
            await _store.SyncUserContactAsync(userId.Value, req.CustomerPhone, req.WhatsAppNumber, ct);
        await _store.SaveChangesAsync(ct);

        foreach (var adminId in await _store.GetAdminUserIdsAsync(ct))
            await _engagement.AddNotificationAsync(adminId, "New Property Requirement Lead",
                $"{request.CustomerName} submitted requirement for {purpose} in North Coast.",
                "property-requirement", ct);
        await _engagement.SaveChangesAsync(ct);

        var dto = await _store.GetPropertyRequirementDtoAsync(req.Id, ct);
        return ServiceResult<PropertyRequirementDto>.Created(dto!, "Thank you. Our North Coast team will contact you with matching properties.");
    }

    public async Task<ServiceResult<PagedResult<PropertyRequirementDto>>> MyRequirementsAsync(int userId, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<PropertyRequirementDto>>.Ok(
            await _store.GetMyRequirementsAsync(userId, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<PagedResult<PropertyRequirementDto>>> AllRequirementsAsync(string? status, int page, int pageSize, CancellationToken ct = default)
        => ServiceResult<PagedResult<PropertyRequirementDto>>.Ok(
            await _store.GetAllRequirementsAsync(status, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));

    public async Task<ServiceResult<PropertyRequirementDto>> SetRequirementStatusAsync(int adminId, int id, UpdateRequirementStatusRequest request, CancellationToken ct = default)
    {
        var req = await _store.GetPropertyRequirementAsync(id, ct);
        if (req is null)
            return ServiceResult<PropertyRequirementDto>.NotFound("Requirement not found.");

        if (!RequestRules.TryParseLeadStatus(request.Status, out var nextStatus))
            return ServiceResult<PropertyRequirementDto>.Fail(
                RequestRules.LeadStatusValidationMessage,
                422,
                new() { new(RequestRules.LeadStatusValidationMessage, "status") });

        if (request.AssignedStaffId.HasValue && !await _store.UserExistsAsync(request.AssignedStaffId.Value, ct))
            return ServiceResult<PropertyRequirementDto>.Fail(
                "Assigned staff user was not found.",
                422,
                new() { new("Assigned staff user was not found.", "assignedStaffId") });

        var oldStatus = req.Status;
        req.Status = nextStatus;
        if (request.Notes is not null)
            req.Notes = request.Notes.Trim();
        if (request.ClearAssignedStaff && !request.AssignedStaffId.HasValue)
            req.AssignedStaffId = null;
        else if (request.AssignedStaffId.HasValue)
            req.AssignedStaffId = request.AssignedStaffId.Value;
        req.UpdatedAt = DateTime.UtcNow;

        await _store.SaveChangesAsync(ct);

        await _audit.LogAsync(adminId, "requirement.status", "PropertyRequirement",
            req.Id.ToString(), oldStatus.ToString(), nextStatus.ToString(), null, ct);

        var dto = await _store.GetPropertyRequirementDtoAsync(req.Id, ct);
        return ServiceResult<PropertyRequirementDto>.Ok(dto!, $"Requirement status updated to {nextStatus}.");
    }

    // User Property Listing Requests ("اعرض عقارك")
    public async Task<ServiceResult<PropertyListingRequestDto>> CreateListingRequestAsync(int userId, CreatePropertyListingRequest request, CancellationToken ct = default)
    {
        int? villageId = request.VillageId.HasValue && request.VillageId.Value > 0 ? request.VillageId.Value : null;
        string? manualVillageName = villageId.HasValue || string.IsNullOrWhiteSpace(request.ManualVillageName)
            ? null
            : request.ManualVillageName.Trim();

        if (villageId.HasValue)
        {
            if (!await _store.VillageExistsAsync(villageId.Value, ct))
                return ServiceResult<PropertyListingRequestDto>.Fail("Village not found.", 422,
                    new() { new("Village not found.", "villageId") });
        }
        else if (string.IsNullOrWhiteSpace(manualVillageName))
        {
            return ServiceResult<PropertyListingRequestDto>.Fail("Village is required — select a village or enter its name.", 422,
                new() { new("Village is required.", "manualVillageName") });
        }

        int? zoneId = request.ZoneId.HasValue && request.ZoneId.Value > 0 ? request.ZoneId.Value : null;
        string? manualZoneName = zoneId.HasValue || string.IsNullOrWhiteSpace(request.ManualZoneName)
            ? null
            : request.ManualZoneName.Trim();

        if (zoneId.HasValue)
        {
            if (!villageId.HasValue || !await _store.ZoneBelongsToVillageAsync(zoneId.Value, villageId.Value, ct))
                return ServiceResult<PropertyListingRequestDto>.Fail("Selected zone does not belong to the selected village.", 422,
                    new() { new("Selected zone does not belong to the selected village.", "zoneId") });
        }

        if (await _store.HasActiveListingRequestAsync(villageId, manualVillageName, request.BuildingNumber, request.UnitNumber, ct))
            return ServiceResult<PropertyListingRequestDto>.Fail("يوجد طلب نشط بالفعل لهذه الوحدة قيد المراجعة / An active listing request already exists for this unit.", 409);

        var purpose = string.IsNullOrWhiteSpace(request.Purpose)
            ? null
            : (request.Purpose.Trim().Equals("Rent", StringComparison.OrdinalIgnoreCase) ? "Rent" : "Sale");

        var entity = new PropertyListingRequest
        {
            RequestNumber = "PENDING",
            UserId = userId,
            VillageId = villageId,
            ZoneId = zoneId,
            ManualVillageName = manualVillageName,
            ManualZoneName = manualZoneName,
            Purpose = purpose,
            BuildingNumber = request.BuildingNumber.Trim(),
            UnitNumber = request.UnitNumber.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            WhatsAppNumber = string.IsNullOrWhiteSpace(request.WhatsAppNumber) ? null : request.WhatsAppNumber.Trim(),
            Status = ListingRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _store.ExecuteInTransactionAsync(async () =>
        {
            await _store.AddListingRequestAsync(entity, ct);
            await _store.SyncUserContactAsync(userId, entity.PhoneNumber, entity.WhatsAppNumber, ct);
            await _store.SaveChangesAsync(ct);

            entity.RequestNumber = $"PLR-{DateTime.UtcNow:yyyy}-{entity.Id:D6}";
            await _store.SaveChangesAsync(ct);
        }, ct);

        // Notify admins
        var adminIds = await _store.GetAdminUserIdsAsync(ct);
        foreach (var adminId in adminIds)
        {
            await _engagement.AddNotificationAsync(adminId, "طلب عرض عقار جديد",
                $"طلب عرض عقار جديد برقم {entity.RequestNumber}. يرجى مراجعة التفاصيل وتحديد موعد المعاينة.",
                "listing-request", ct);
        }
        await _engagement.SaveChangesAsync(ct);

        await _audit.LogAsync(userId, "listing-request.created", "PropertyListingRequest",
            entity.Id.ToString(), null, entity.RequestNumber, null, ct);

        var dto = await _store.GetListingRequestDtoAsync(entity.Id, ct);
        return ServiceResult<PropertyListingRequestDto>.Created(dto!, "تم استلام طلبك بنجاح. فريق Darcom هيتواصل معاك قريبًا لتحديد موعد معاينة الوحدة.");
    }

    public async Task<ServiceResult<PagedResult<PropertyListingRequestDto>>> MyListingRequestsAsync(int userId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var result = await _store.GetMyListingRequestsAsync(userId, page, pageSize, ct);
        // Owner must not see internal admin notes
        var sanitizedItems = result.Data.Select(item => item with { AdminNotes = null }).ToList();
        var sanitizedResult = new PagedResult<PropertyListingRequestDto>(sanitizedItems, result.Page, result.PageSize, result.TotalCount, result.TotalPages);
        return ServiceResult<PagedResult<PropertyListingRequestDto>>.Ok(sanitizedResult);
    }

    public async Task<ServiceResult<PagedResult<PropertyListingRequestDto>>> AllListingRequestsAsync(string? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var result = await _store.GetAllListingRequestsAsync(status, page, pageSize, ct);
        return ServiceResult<PagedResult<PropertyListingRequestDto>>.Ok(result);
    }

    public async Task<ServiceResult<PropertyListingRequestDto>> GetListingRequestByIdAsync(int id, int? currentUserId, bool isAdmin, CancellationToken ct = default)
    {
        var dto = await _store.GetListingRequestDtoAsync(id, ct);
        if (dto is null)
            return ServiceResult<PropertyListingRequestDto>.NotFound("Listing request not found.");

        if (!isAdmin && dto.UserId != currentUserId)
            return ServiceResult<PropertyListingRequestDto>.Fail("You are not authorized to view this request.", 403);

        if (!isAdmin)
            dto = dto with { AdminNotes = null };

        return ServiceResult<PropertyListingRequestDto>.Ok(dto);
    }

    public async Task<ServiceResult<PropertyListingRequestDto>> SetListingRequestStatusAsync(int adminId, int id, UpdateListingRequestStatusRequest request, CancellationToken ct = default)
    {
        var entity = await _store.GetListingRequestAsync(id, ct);
        if (entity is null)
            return ServiceResult<PropertyListingRequestDto>.NotFound("Listing request not found.");

        if (!Enum.TryParse<ListingRequestStatus>(request.Status.Replace(" ", ""), true, out var nextStatus))
            return ServiceResult<PropertyListingRequestDto>.Fail("Invalid listing request status.", 422);

        entity.Status = nextStatus;
        if (request.AdminNotes != null)
            entity.AdminNotes = request.AdminNotes.Trim();
        if (request.InspectionDate.HasValue)
            entity.InspectionDate = request.InspectionDate.Value;
        if (request.AssignedAdminId.HasValue)
            entity.AssignedAdminId = request.AssignedAdminId.Value;
        else if (entity.AssignedAdminId == null)
            entity.AssignedAdminId = adminId;

        entity.UpdatedAt = DateTime.UtcNow;
        await _store.SaveChangesAsync(ct);

        // Notify user about status change
        await _engagement.AddNotificationAsync(entity.UserId,
            $"طلب عرض عقارك {entity.RequestNumber}",
            $"تم تحديث حالة طلبك إلى: {nextStatus}",
            "listing-request-status", ct);
        await _engagement.SaveChangesAsync(ct);

        await _audit.LogAsync(adminId, "listing-request.status", "PropertyListingRequest",
            entity.Id.ToString(), null, entity.Status.ToString(), null, ct);

        var dto = await _store.GetListingRequestDtoAsync(entity.Id, ct);
        return ServiceResult<PropertyListingRequestDto>.Ok(dto!, $"Listing request status updated to {nextStatus}.");
    }
}

public sealed class RequestFailure : Exception
{
    public int StatusCode { get; }
    public List<ApiError> Errors { get; }

    public RequestFailure(int statusCode, string message, List<ApiError>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors ?? new();
    }
}
