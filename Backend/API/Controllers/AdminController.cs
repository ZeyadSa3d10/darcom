using Application.Common;
using Application.DTOs;
using Application.Services;
using Application.Storage;
using Application.Stores;
using Application.Validators;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

/// <summary>
/// Admin surface: metrics, approval pipeline, request queues, users, reviews,
/// inquiries, villages & zones, property types, broker workflows, property requirements, and audit trail.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
[EnableRateLimiting("admin-write")]
public sealed class AdminController : ApiBaseController
{
    private readonly IRequestService _requests;
    private readonly ISellerService _seller;
    private readonly IAdminService _admin;
    private readonly IAuditWriter _audit;
    private readonly IPropertyService _properties;

    public AdminController(
        IRequestService requests,
        ISellerService seller,
        IAdminService admin,
        IAuditWriter audit,
        IPropertyService properties)
    {
        _requests = requests;
        _seller = seller;
        _admin = admin;
        _audit = audit;
        _properties = properties;
    }

    /// <response code="200">Caller holds the Admin role.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">Authenticated but not an Admin.</response>
    [HttpGet("ping")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public ActionResult<ApiResponse<object?>> Ping()
        => Ok(ApiResponse<object?>.Ok("Admin access confirmed."));

    /// <summary>Operational metrics for the dashboard overview.</summary>
    [HttpGet("dashboard")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<DashboardDto>), 200)]
    public Task<ActionResult<ApiResponse<DashboardDto>>> Dashboard(CancellationToken ct)
        => SendAsync(new Application.Features.Admin.Queries.GetAdminDashboardQuery(), ct);

    /// <summary>All properties in any status (admin search). Reuses the catalog search.</summary>
    [HttpGet("properties")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PropertyListDto>>), 200)]
    public Task<ActionResult<ApiResponse<PagedResult<PropertyListDto>>>> Properties(
        [FromQuery] PropertyQuery query,
        CancellationToken ct)
        => SendAsync(new Application.Features.Properties.Queries.GetPropertiesQuery(query, true), ct);

    /// <summary>Admin-only property details including private owner contact and unpublished statuses.</summary>
    [HttpGet("properties/{id:int}")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 200)]
    [ProducesResponseType(404)]
    public Task<ActionResult<ApiResponse<PropertyDetailsDto>>> PropertyById(int id, CancellationToken ct)
        => SendAsync(new Application.Features.Properties.Queries.GetPropertyByIdQuery(id, true), ct);

    [HttpGet("purchase-requests")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PurchaseRequestDto>>), 200)]
    public Task<ActionResult<ApiResponse<PagedResult<PurchaseRequestDto>>>> PurchaseRequests(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken ct = default)
        => SendAsync(new Application.Features.Bookings.Queries.GetAllPurchasesQuery(status, page, pageSize), ct);

    [HttpGet("purchase-requests/{id:int}")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseRequestDto>), 200)]
    [ProducesResponseType(404)]
    public Task<ActionResult<ApiResponse<PurchaseRequestDto>>> PurchaseRequestById(int id, CancellationToken ct)
        => SendAsync(new Application.Features.Bookings.Queries.GetPurchaseRequestByIdQuery(id), ct);

    /// <summary>Drive the request state machine. Illegal transitions are rejected (422).</summary>
    [HttpPut("purchase-requests/{id:int}/status")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseRequestDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseRequestDto>), 422)]
    public Task<ActionResult<ApiResponse<PurchaseRequestDto>>> SetPurchaseStatus(
        int id,
        [FromBody] UpdateRequestStatusRequest request,
        CancellationToken ct)
        => SendAsync(new Application.Features.Bookings.Commands.UpdatePurchaseStatusCommand(CurrentUserId(), id, request, ClientIp()), ct);

    [HttpGet("booking-requests")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BookingRequestDto>>), 200)]
    public Task<ActionResult<ApiResponse<PagedResult<BookingRequestDto>>>> BookingRequests(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken ct = default)
        => SendAsync(new Application.Features.Bookings.Queries.GetAllBookingsQuery(status, page, pageSize), ct);

    [HttpGet("booking-requests/{id:int}")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<BookingRequestDto>), 200)]
    [ProducesResponseType(404)]
    public Task<ActionResult<ApiResponse<BookingRequestDto>>> BookingRequestById(int id, CancellationToken ct)
        => SendAsync(new Application.Features.Bookings.Queries.GetBookingRequestByIdQuery(id), ct);

    [HttpGet("booking-requests/{id:int}/availability")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<BookingAvailabilityDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<BookingAvailabilityDto>), 404)]
    [ProducesResponseType(typeof(ApiResponse<BookingAvailabilityDto>), 422)]
    public Task<ActionResult<ApiResponse<BookingAvailabilityDto>>> CheckBookingAvailability(
        int id, CancellationToken ct)
        => SendAsync(new Application.Features.Bookings.Queries.CheckBookingAvailabilityQuery(id), ct);

    [HttpGet("booking-requests/{id:int}/nearest-available-dates")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<List<AvailableRentalDateDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<List<AvailableRentalDateDto>>), 404)]
    [ProducesResponseType(typeof(ApiResponse<List<AvailableRentalDateDto>>), 422)]
    public Task<ActionResult<ApiResponse<List<AvailableRentalDateDto>>>> NearestAvailableRentalDates(
        int id, CancellationToken ct)
        => SendAsync(new Application.Features.Bookings.Queries.GetNearestAvailableRentalDatesQuery(id), ct);

    [HttpGet("booking-requests/{id:int}/available-rentals")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PropertyListDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PropertyListDto>>), 404)]
    public Task<ActionResult<ApiResponse<PagedResult<PropertyListDto>>>> AvailableRentalAlternatives(
        int id, [FromQuery] int? villageId, [FromQuery] int? propertyTypeId,
        [FromQuery] int? bedrooms, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12, CancellationToken ct = default)
        => SendAsync(new Application.Features.Bookings.Queries.SearchAlternativeRentalPropertiesQuery(
            id, villageId, propertyTypeId, bedrooms, page, pageSize), ct);

    [HttpPut("booking-requests/{id:int}/status")]
    [ProducesResponseType(typeof(ApiResponse<BookingRequestDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<BookingRequestDto>), 422)]
    public Task<ActionResult<ApiResponse<BookingRequestDto>>> SetBookingStatus(
        int id,
        [FromBody] UpdateRequestStatusRequest request,
        CancellationToken ct)
        => SendAsync(new Application.Features.Bookings.Commands.UpdateBookingStatusCommand(CurrentUserId(), id, request, ClientIp()), ct);

    /// <summary>Confirmed rental periods for a property.</summary>
    [HttpGet("properties/{propertyId:int}/rental-periods")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<List<RentalPeriodDto>>), 200)]
    public Task<ActionResult<ApiResponse<List<RentalPeriodDto>>>> PropertyRentalPeriods(
        int propertyId, CancellationToken ct)
        => SendAsync(new Application.Features.Properties.Queries.GetRentalPeriodsQuery(CurrentUserId(), true, propertyId), ct);

    [HttpPost("properties/{propertyId:int}/rental-periods")]
    [ProducesResponseType(typeof(ApiResponse<RentalPeriodDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<RentalPeriodDto>), 409)]
    [ProducesResponseType(typeof(ApiResponse<RentalPeriodDto>), 422)]
    public Task<ActionResult<ApiResponse<RentalPeriodDto>>> AddPropertyRentalPeriod(
        int propertyId, [FromBody] CreateRentalPeriodRequest request, CancellationToken ct)
        => SendAsync(new Application.Features.Properties.Commands.AddRentalPeriodCommand(CurrentUserId(), propertyId, request), ct);

    [HttpDelete("properties/{propertyId:int}/rental-periods/{periodId:int}")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    [ProducesResponseType(404)]
    public Task<ActionResult<ApiResponse<object?>>> DeletePropertyRentalPeriod(
        int propertyId, int periodId, CancellationToken ct)
        => SendAsync(new Application.Features.Properties.Commands.DeleteRentalPeriodCommand(CurrentUserId(), propertyId, periodId), ct);

    /// <summary>Approve a pending-review property -> Published (notifies owner, writes audit).</summary>
    [HttpPut("properties/{id:int}/approve")]
    [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 409)]
    public Task<ActionResult<ApiResponse<PropertyDetailsDto>>> ApproveProperty(
        int id, CancellationToken ct)
        => SendAsync(new Application.Features.Properties.Commands.ApprovePropertyCommand(CurrentUserId(), id, ClientIp()), ct);

    [HttpPut("properties/{id:int}/reject")]
    [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 409)]
    public Task<ActionResult<ApiResponse<PropertyDetailsDto>>> RejectProperty(
        int id,
        [FromBody] RejectPropertyRequest request,
        CancellationToken ct)
        => SendAsync(new Application.Features.Properties.Commands.RejectPropertyCommand(CurrentUserId(), id, request.Reason, ClientIp()), ct);

    /// <summary>Searchable & role-filterable user table. Role changes are audited.</summary>
    [HttpGet("users")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdminUserDto>>), 200)]
    public Task<ActionResult<ApiResponse<PagedResult<AdminUserDto>>>> Users(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => SendAsync(new Application.Features.Admin.Queries.GetAdminUsersQuery(search, role, page, pageSize), ct);

    /// <summary>Identity roles configured in the platform for dynamic User Management filtering.</summary>
    [HttpGet("roles")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<List<string>>), 200)]
    public Task<ActionResult<ApiResponse<List<string>>>> Roles(CancellationToken ct = default)
        => SendAsync(new Application.Features.Admin.Queries.GetAdminRolesQuery(), ct);

    [HttpPut("users/{id:int}/role")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), 422)]
    public Task<ActionResult<ApiResponse<AdminUserDto>>> SetUserRole(
        int id, [FromBody] SetUserRoleRequest request, CancellationToken ct)
        => SendAsync(new Application.Features.Admin.Commands.SetUserRoleCommand(
            CurrentUserId(), id, request with { Role = request.Role?.Trim() ?? string.Empty }, ClientIp()), ct);

    [HttpGet("agents")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<List<AdminAgentDto>>), 200)]
    public Task<ActionResult<ApiResponse<List<AdminAgentDto>>>> Agents(CancellationToken ct)
        => SendAsync(new Application.Features.Admin.Queries.GetAdminAgentsQuery(), ct);

    [HttpGet("reviews")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdminReviewDto>>), 200)]
    public Task<ActionResult<ApiResponse<PagedResult<AdminReviewDto>>>> Reviews(
        [FromQuery] bool? approved,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => SendAsync(new Application.Features.Admin.Queries.GetAdminReviewsQuery(approved, page, pageSize), ct);

    [HttpPut("reviews/{id:int}/approval")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    public Task<ActionResult<ApiResponse<object?>>> SetReviewApproval(
        int id, [FromBody] SetReviewApprovalRequest request, CancellationToken ct)
        => SendAsync(new Application.Features.Admin.Commands.SetReviewApprovalCommand(CurrentUserId(), id, request.Approved, ClientIp()), ct);

    [HttpDelete("reviews/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    public Task<ActionResult<ApiResponse<object?>>> DeleteReview(int id, CancellationToken ct)
        => SendAsync(new Application.Features.Admin.Commands.DeleteReviewCommand(CurrentUserId(), id, ClientIp()), ct);

    [HttpPut("inquiries/{id:int}/read")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    public Task<ActionResult<ApiResponse<object?>>> MarkInquiryRead(int id, CancellationToken ct)
        => SendAsync(new Application.Features.Inquiries.Commands.MarkInquiryReadCommand(id), ct);

    [HttpGet("audit-logs")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), 200)]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> AuditLogs(
        [FromQuery] string? entity,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var logs = await _audit.GetLogsAsync(entity, Math.Max(1, page), Math.Clamp(pageSize, 1, 100), ct);
        return Ok(ApiResponse<PagedResult<AuditLogDto>>.Ok(logs));
    }

    // ==========================================
    // Village & Zone CRUD (Requirements 3 & 13)
    // ==========================================

    [HttpGet("villages")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<List<VillageDto>>), 200)]
    public async Task<ActionResult<ApiResponse<List<VillageDto>>>> GetVillages(
        [FromQuery] bool includeInactive = true, CancellationToken ct = default)
    {
        var result = await _admin.GetVillagesAsync(includeInactive, ct);
        return Ok(ApiResponse<List<VillageDto>>.Ok(result.Data!));
    }

    [HttpGet("villages/{id:int}")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 404)]
    public async Task<ActionResult<ApiResponse<VillageDto>>> GetVillageById(int id, CancellationToken ct)
    {
        var result = await _admin.GetVillageByIdAsync(id, ct);
        return StatusCode(result.StatusCode, result.Succeeded
            ? ApiResponse<VillageDto>.Ok(result.Data!, result.Message)
            : ApiResponse<VillageDto>.Fail(result.Message, result.Errors));
    }

    [HttpPost("villages")]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 422)]
    public Task<ActionResult<ApiResponse<VillageDto>>> CreateVillage(
        [FromBody] CreateVillageRequest request,
        [FromServices] CreateVillageValidator validator,
        CancellationToken ct)
        => ValidateAndExecute(validator, request, () => _admin.CreateVillageAsync(request, ct), ct);

    [HttpPut("villages/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 404)]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 422)]
    public Task<ActionResult<ApiResponse<VillageDto>>> UpdateVillage(
        int id,
        [FromBody] UpdateVillageRequest request,
        [FromServices] UpdateVillageValidator validator,
        CancellationToken ct)
        => ValidateAndExecute(validator, request, () => _admin.UpdateVillageAsync(id, request, ct), ct);

    [HttpPost("villages/{id:int}/image")]
    [EnableRateLimiting("media-write")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 404)]
    [ProducesResponseType(typeof(ApiResponse<VillageDto>), 422)]
    public async Task<ActionResult<ApiResponse<VillageDto>>> UploadVillageImage(
        int id,
        IFormFile file,
        [FromServices] IStorageProvider storage,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return StatusCode(422, ApiResponse<VillageDto>.Fail("Image file is required.", new() { new("Image file is required.", "file") }));

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
            return StatusCode(422, ApiResponse<VillageDto>.Fail("Only JPG, JPEG, PNG, or WEBP images are supported.", new() { new("Unsupported image format.", "file") }));

        var village = await _admin.GetVillageByIdAsync(id, ct);
        if (village.Data is null)
            return NotFound(ApiResponse<VillageDto>.Fail("Village not found."));

        await using var stream = file.OpenReadStream();
        var url = await storage.SaveAsync(stream, file.FileName, file.ContentType, "villages", ct);

        var updateResult = await _admin.UpdateVillageAsync(id, new UpdateVillageRequest(null, null, null, url, null), ct);
        return StatusCode(updateResult.StatusCode, updateResult.Succeeded
            ? ApiResponse<VillageDto>.Ok(updateResult.Data!, "Village image uploaded successfully.")
            : ApiResponse<VillageDto>.Fail(updateResult.Message, updateResult.Errors));
    }

    [HttpDelete("villages/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object?>), 409)]
    public async Task<ActionResult<ApiResponse<object?>>> DeleteVillage(int id, CancellationToken ct)
    {
        var result = await _admin.DeleteVillageAsync(id, ct);
        return StatusCode(result.StatusCode, result.Succeeded
            ? ApiResponse<object?>.Ok(result.Message)
            : ApiResponse<object?>.Fail(result.Message, result.Errors));
    }

    [HttpGet("villages/{villageId:int}/zones")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<List<ZoneDto>>), 200)]
    [ProducesResponseType(typeof(ApiResponse<List<ZoneDto>>), 404)]
    public async Task<ActionResult<ApiResponse<List<ZoneDto>>>> GetZones(
        int villageId, [FromQuery] bool includeInactive = true, CancellationToken ct = default)
    {
        var result = await _admin.GetZonesByVillageIdAsync(villageId, includeInactive, ct);
        return StatusCode(result.StatusCode, result.Succeeded
            ? ApiResponse<List<ZoneDto>>.Ok(result.Data!, result.Message)
            : ApiResponse<List<ZoneDto>>.Fail(result.Message, result.Errors));
    }

    [HttpGet("villages/{villageId:int}/zones/{zoneId:int}")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<ZoneDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<ZoneDto>), 404)]
    public async Task<ActionResult<ApiResponse<ZoneDto>>> GetZoneById(int villageId, int zoneId, CancellationToken ct)
    {
        var result = await _admin.GetZoneByIdAsync(villageId, zoneId, ct);
        return StatusCode(result.StatusCode, result.Succeeded
            ? ApiResponse<ZoneDto>.Ok(result.Data!, result.Message)
            : ApiResponse<ZoneDto>.Fail(result.Message, result.Errors));
    }

    [HttpPost("villages/{villageId:int}/zones")]
    [ProducesResponseType(typeof(ApiResponse<ZoneDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<ZoneDto>), 422)]
    public Task<ActionResult<ApiResponse<ZoneDto>>> CreateZone(
        int villageId,
        [FromBody] CreateZoneRequest request,
        [FromServices] CreateZoneValidator validator,
        CancellationToken ct)
        => ValidateAndExecute(validator, request, () => _admin.CreateZoneAsync(villageId, request, ct), ct);

    [HttpPut("villages/{villageId:int}/zones/{zoneId:int}")]
    [ProducesResponseType(typeof(ApiResponse<ZoneDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<ZoneDto>), 404)]
    [ProducesResponseType(typeof(ApiResponse<ZoneDto>), 422)]
    public Task<ActionResult<ApiResponse<ZoneDto>>> UpdateZone(
        int villageId,
        int zoneId,
        [FromBody] UpdateZoneRequest request,
        [FromServices] UpdateZoneValidator validator,
        CancellationToken ct)
        => ValidateAndExecute(validator, request, () => _admin.UpdateZoneAsync(villageId, zoneId, request, ct), ct);

    [HttpDelete("villages/{villageId:int}/zones/{zoneId:int}")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object?>), 409)]
    public async Task<ActionResult<ApiResponse<object?>>> DeleteZone(int villageId, int zoneId, CancellationToken ct)
    {
        var result = await _admin.DeleteZoneAsync(villageId, zoneId, ct);
        return StatusCode(result.StatusCode, result.Succeeded
            ? ApiResponse<object?>.Ok(result.Message)
            : ApiResponse<object?>.Fail(result.Message, result.Errors));
    }

    // ==========================================
    // Property Types CRUD (Requirements 5 & 13)
    // ==========================================

    [HttpGet("property-types")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<List<PropertyTypeDto>>), 200)]
    public async Task<ActionResult<ApiResponse<List<PropertyTypeDto>>>> GetPropertyTypes(CancellationToken ct)
    {
        var result = await _admin.GetPropertyTypesAsync(ct);
        return Ok(ApiResponse<List<PropertyTypeDto>>.Ok(result.Data!));
    }

    [HttpGet("property-types/{id:int}")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PropertyTypeDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyTypeDto>), 404)]
    public async Task<ActionResult<ApiResponse<PropertyTypeDto>>> GetPropertyTypeById(int id, CancellationToken ct)
    {
        var result = await _admin.GetPropertyTypeByIdAsync(id, ct);
        return StatusCode(result.StatusCode, result.Succeeded
            ? ApiResponse<PropertyTypeDto>.Ok(result.Data!, result.Message)
            : ApiResponse<PropertyTypeDto>.Fail(result.Message, result.Errors));
    }

    [HttpPost("property-types")]
    [ProducesResponseType(typeof(ApiResponse<PropertyTypeDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<PropertyTypeDto>), 422)]
    public Task<ActionResult<ApiResponse<PropertyTypeDto>>> CreatePropertyType(
        [FromBody] CreatePropertyTypeRequest request,
        [FromServices] CreatePropertyTypeValidator validator,
        CancellationToken ct)
        => ValidateAndExecute(validator, request, () => _admin.CreatePropertyTypeAsync(request, ct), ct);

    [HttpPut("property-types/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<PropertyTypeDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyTypeDto>), 404)]
    [ProducesResponseType(typeof(ApiResponse<PropertyTypeDto>), 422)]
    public Task<ActionResult<ApiResponse<PropertyTypeDto>>> UpdatePropertyType(
        int id,
        [FromBody] UpdatePropertyTypeRequest request,
        [FromServices] UpdatePropertyTypeValidator validator,
        CancellationToken ct)
        => ValidateAndExecute(validator, request, () => _admin.UpdatePropertyTypeAsync(id, request, ct), ct);

    [HttpDelete("property-types/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object?>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object?>), 409)]
    public async Task<ActionResult<ApiResponse<object?>>> DeletePropertyType(int id, CancellationToken ct)
    {
        var result = await _admin.DeletePropertyTypeAsync(id, ct);
        return StatusCode(result.StatusCode, result.Succeeded
            ? ApiResponse<object?>.Ok(result.Message)
            : ApiResponse<object?>.Fail(result.Message, result.Errors));
    }

    // ==========================================
    // Property Requirement Leads (Requirement 10)
    // ==========================================

    [HttpGet("requirements")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PropertyRequirementDto>>), 200)]
    public Task<ActionResult<ApiResponse<PagedResult<PropertyRequirementDto>>>> GetRequirements(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => SendAsync(new Application.Features.ViewingRequests.Queries.GetAllRequirementsQuery(status, page, pageSize), ct);

    [HttpPut("requirements/{id:int}/status")]
    [ProducesResponseType(typeof(ApiResponse<PropertyRequirementDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyRequirementDto>), 422)]
    public Task<ActionResult<ApiResponse<PropertyRequirementDto>>> SetRequirementStatus(
        int id,
        [FromBody] UpdateRequirementStatusRequest request,
        CancellationToken ct)
        => SendAsync(new Application.Features.ViewingRequests.Commands.UpdateRequirementStatusCommand(CurrentUserId(), id, request), ct);

    // ==========================================
    // Property Listing Requests ("اعرض عقارك")
    // ==========================================

    [HttpGet("property-listing-requests")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PropertyListingRequestDto>>), 200)]
    public Task<ActionResult<ApiResponse<PagedResult<PropertyListingRequestDto>>>> GetListingRequests(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => SendAsync(new Application.Features.ViewingRequests.Queries.GetAllListingRequestsQuery(status, page, pageSize), ct);

    [HttpGet("property-listing-requests/{id:int}")]
    [EnableRateLimiting("api-read")]
    [ProducesResponseType(typeof(ApiResponse<PropertyListingRequestDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyListingRequestDto>), 404)]
    public Task<ActionResult<ApiResponse<PropertyListingRequestDto>>> GetListingRequestById(
        int id, CancellationToken ct = default)
        => SendAsync(new Application.Features.ViewingRequests.Queries.GetListingRequestByIdQuery(id, CurrentUserId(), true), ct);

    [HttpPut("property-listing-requests/{id:int}/status")]
    [ProducesResponseType(typeof(ApiResponse<PropertyListingRequestDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyListingRequestDto>), 422)]
    public Task<ActionResult<ApiResponse<PropertyListingRequestDto>>> SetListingRequestStatus(
        int id,
        [FromBody] UpdateListingRequestStatusRequest request,
        CancellationToken ct)
        => SendAsync(new Application.Features.ViewingRequests.Commands.UpdateListingRequestStatusCommand(CurrentUserId(), id, request), ct);

    [HttpPost("property-listing-requests/{id:int}/create-property")]
      [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<PropertyDetailsDto>), 422)]
    public Task<ActionResult<ApiResponse<PropertyDetailsDto>>> CreatePropertyFromListingRequest(
        int id,
        [FromBody] CreatePropertyRequest request,
        CancellationToken ct)
    {
        request.PropertyListingRequestId = id;
        return SendAsync(new Application.Features.Properties.Commands.CreatePropertyCommand(CurrentUserId(), "Admin", request), ct);
    }

    private string? ClientIp()
        => HttpContext.Connection.RemoteIpAddress?.ToString();
}
