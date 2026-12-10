using System.Security.Claims;

namespace API.Security;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Principal?.FindFirstValue("sub");
            return int.TryParse(raw, out var userId) ? userId : null;
        }
    }

    public IReadOnlyCollection<int> RoleIds => Principal?.FindAll("RoleId")
        .Select(claim => int.TryParse(claim.Value, out var roleId) ? roleId : 0)
        .Where(roleId => roleId > 0)
        .Distinct()
        .ToArray() ?? Array.Empty<int>();

    public IReadOnlyCollection<string> Roles => Principal?.FindAll(ClaimTypes.Role)
        .Select(claim => claim.Value)
        .Where(role => !string.IsNullOrWhiteSpace(role))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray() ?? Array.Empty<string>();

    public bool HasRole(string roleName)
        => Roles.Contains(roleName, StringComparer.OrdinalIgnoreCase);
}
