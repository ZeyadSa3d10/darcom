using Application.Common;
using Application.Common.Messaging;
using Application.DTOs;
using Application.Services;
using MediatR;

namespace Application.Features.Bookings.Queries;

public sealed record GetMyBookingsQuery(int UserId, int Page, int PageSize)
    : IQuery<PagedResult<BookingRequestDto>>;

public sealed class GetMyBookingsQueryHandler
    : IRequestHandler<GetMyBookingsQuery, ServiceResult<PagedResult<BookingRequestDto>>>
{
    private readonly IRequestService _requests;

    public GetMyBookingsQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<PagedResult<BookingRequestDto>>> Handle(
        GetMyBookingsQuery request, CancellationToken ct)
        => _requests.MyBookingsAsync(request.UserId, request.Page, request.PageSize, ct);
}

public sealed record GetAllBookingsQuery(string? Status, int Page, int PageSize)
    : IQuery<PagedResult<BookingRequestDto>>;

public sealed class GetAllBookingsQueryHandler
    : IRequestHandler<GetAllBookingsQuery, ServiceResult<PagedResult<BookingRequestDto>>>
{
    private readonly IRequestService _requests;

    public GetAllBookingsQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<PagedResult<BookingRequestDto>>> Handle(
        GetAllBookingsQuery request, CancellationToken ct)
        => _requests.AllBookingsAsync(request.Status, request.Page, request.PageSize, ct);
}

public sealed record GetMyPurchasesQuery(int UserId, int Page, int PageSize)
    : IQuery<PagedResult<PurchaseRequestDto>>;

public sealed class GetMyPurchasesQueryHandler
    : IRequestHandler<GetMyPurchasesQuery, ServiceResult<PagedResult<PurchaseRequestDto>>>
{
    private readonly IRequestService _requests;

    public GetMyPurchasesQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<PagedResult<PurchaseRequestDto>>> Handle(
        GetMyPurchasesQuery request, CancellationToken ct)
        => _requests.MyPurchasesAsync(request.UserId, request.Page, request.PageSize, ct);
}

public sealed record GetAllPurchasesQuery(string? Status, int Page, int PageSize)
    : IQuery<PagedResult<PurchaseRequestDto>>;

public sealed class GetAllPurchasesQueryHandler
    : IRequestHandler<GetAllPurchasesQuery, ServiceResult<PagedResult<PurchaseRequestDto>>>
{
    private readonly IRequestService _requests;

    public GetAllPurchasesQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<PagedResult<PurchaseRequestDto>>> Handle(
        GetAllPurchasesQuery request, CancellationToken ct)
        => _requests.AllPurchasesAsync(request.Status, request.Page, request.PageSize, ct);
}

public sealed record GetPurchaseRequestByIdQuery(int RequestId)
    : IQuery<PurchaseRequestDto>;

public sealed class GetPurchaseRequestByIdQueryHandler
    : IRequestHandler<GetPurchaseRequestByIdQuery, ServiceResult<PurchaseRequestDto>>
{
    private readonly IRequestService _requests;

    public GetPurchaseRequestByIdQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<PurchaseRequestDto>> Handle(
        GetPurchaseRequestByIdQuery request, CancellationToken ct)
        => _requests.GetPurchaseByIdAsync(request.RequestId, ct);
}

public sealed record GetBookingRequestByIdQuery(int RequestId)
    : IQuery<BookingRequestDto>;

public sealed class GetBookingRequestByIdQueryHandler
    : IRequestHandler<GetBookingRequestByIdQuery, ServiceResult<BookingRequestDto>>
{
    private readonly IRequestService _requests;

    public GetBookingRequestByIdQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<BookingRequestDto>> Handle(
        GetBookingRequestByIdQuery request, CancellationToken ct)
        => _requests.GetBookingByIdAsync(request.RequestId, ct);
}

public sealed record CheckBookingAvailabilityQuery(int BookingRequestId)
    : IQuery<BookingAvailabilityDto>;

public sealed class CheckBookingAvailabilityQueryHandler
    : IRequestHandler<CheckBookingAvailabilityQuery, ServiceResult<BookingAvailabilityDto>>
{
    private readonly IRequestService _requests;

    public CheckBookingAvailabilityQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<BookingAvailabilityDto>> Handle(
        CheckBookingAvailabilityQuery request, CancellationToken ct)
        => _requests.CheckBookingAvailabilityAsync(request.BookingRequestId, ct);
}

public sealed record GetNearestAvailableRentalDatesQuery(int BookingRequestId)
    : IQuery<List<AvailableRentalDateDto>>;

public sealed class GetNearestAvailableRentalDatesQueryHandler
    : IRequestHandler<GetNearestAvailableRentalDatesQuery, ServiceResult<List<AvailableRentalDateDto>>>
{
    private readonly IRequestService _requests;

    public GetNearestAvailableRentalDatesQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<List<AvailableRentalDateDto>>> Handle(
        GetNearestAvailableRentalDatesQuery request, CancellationToken ct)
        => _requests.GetNearestAvailableRentalDatesAsync(request.BookingRequestId, ct);
}

public sealed record SearchAlternativeRentalPropertiesQuery(
    int BookingRequestId, int? VillageId, int? PropertyTypeId, int? Bedrooms, int Page, int PageSize)
    : IQuery<PagedResult<PropertyListDto>>;

public sealed class SearchAlternativeRentalPropertiesQueryHandler
    : IRequestHandler<SearchAlternativeRentalPropertiesQuery, ServiceResult<PagedResult<PropertyListDto>>>
{
    private readonly IRequestService _requests;

    public SearchAlternativeRentalPropertiesQueryHandler(IRequestService requests) => _requests = requests;

    public Task<ServiceResult<PagedResult<PropertyListDto>>> Handle(
        SearchAlternativeRentalPropertiesQuery request, CancellationToken ct)
        => _requests.SearchAlternativeRentalsAsync(request.BookingRequestId, request.VillageId,
            request.PropertyTypeId, request.Bedrooms, request.Page, request.PageSize, ct);
}

