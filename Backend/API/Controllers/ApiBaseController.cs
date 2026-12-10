using System.Security.Claims;
using Application.Common;
using Application.Services;
using API.Security;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>Base controller: consistent envelope + MediatR dispatch + FluentValidation.</summary>
public abstract class ApiBaseController : ControllerBase
{
    private IMediator? _mediator;
    protected IMediator Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<IMediator>();

    protected async Task<ActionResult<ApiResponse<TOut>>> SendAsync<TOut>(
        IRequest<ServiceResult<TOut>> request,
        CancellationToken ct)
    {
        try
        {
            var result = await Mediator.Send(request, ct);
            return StatusCode(result.StatusCode, result.Succeeded
                ? ApiResponse<TOut>.Ok(result.Data!, result.Message)
                : ApiResponse<TOut>.Fail(result.Message, result.Errors));
        }
        catch (RequestFailure ex)
        {
            return StatusCode(ex.StatusCode, ApiResponse<TOut>.Fail(ex.Message, ex.Errors));
        }
    }
    protected async Task<ActionResult<ApiResponse<TOut>>> ValidateAndExecute<TIn, TOut>(
        IValidator<TIn> validator,
        TIn request,
        Func<Task<ServiceResult<TOut>>> action,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .Select(e => new ApiError(e.ErrorMessage, ToCamel(e.PropertyName)))
                .ToList();
            return StatusCode(422, ApiResponse<TOut>.Fail("Validation failed.", errors));
        }

        try
        {
            var result = await action();
            return StatusCode(result.StatusCode, result.Succeeded
                ? ApiResponse<TOut>.Ok(result.Data!, result.Message)
                : ApiResponse<TOut>.Fail(result.Message, result.Errors));
        }
        catch (RequestFailure ex)
        {
            return StatusCode(ex.StatusCode, ApiResponse<TOut>.Fail(ex.Message, ex.Errors));
        }
    }

    /// <summary>Executes a transactional service call, mapping <see cref="RequestFailure"/> to HTTP.</summary>
    protected async Task<ActionResult<ApiResponse<T>>> ExecuteTransactional<T>(
        Func<Task<ServiceResult<T>>> action)
    {
        try
        {
            var result = await action();
            return StatusCode(result.StatusCode, result.Succeeded
                ? ApiResponse<T>.Ok(result.Data!, result.Message)
                : ApiResponse<T>.Fail(result.Message, result.Errors));
        }
        catch (RequestFailure ex)
        {
            return StatusCode(ex.StatusCode, ApiResponse<T>.Fail(ex.Message, ex.Errors));
        }
    }

    private static string ToCamel(string name)
        => string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];

    private ICurrentUser CurrentUser => HttpContext.RequestServices.GetRequiredService<ICurrentUser>();

    protected int CurrentUserId()
        => CurrentUser.UserId ?? throw new UnauthorizedAccessException();

    protected int? TryGetCurrentUserId()
    {
        return CurrentUser.UserId;
    }

    protected string? CurrentRole()
        => new[] { "Admin", "Agent", "Seller" }.FirstOrDefault(CurrentUser.HasRole)
            ?? CurrentUser.Roles.FirstOrDefault();

    protected bool IsAdmin()
        => CurrentUser.HasRole("Admin");
}
