namespace API.Security;

/// <summary>Trusted request identity and current database roles attached during authentication.</summary>
public interface ICurrentUser
{
    int? UserId { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<int> RoleIds { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool HasRole(string roleName);
}
