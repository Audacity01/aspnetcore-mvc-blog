namespace MvcBlog.Web.Repositories;

/// <summary>A user and the names of their roles.</summary>
public sealed record UserSummary(string Id, string UserName, string Email, IReadOnlyList<string> Roles);

public interface IUserRepository
{
    /// <summary>All users with their roles, in two queries whatever the number of users.</summary>
    Task<IReadOnlyList<UserSummary>> GetAllWithRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>User names for a set of user ids, in one query (no lookup per comment).</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetUserNamesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);
}
