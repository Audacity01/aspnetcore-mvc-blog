using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Data;

namespace MvcBlog.Web.Repositories;

public class UserRepository(AuthDbContext db) : IUserRepository
{
    public async Task<IReadOnlyList<UserSummary>> GetAllWithRolesAsync(CancellationToken cancellationToken = default)
    {
        var users = await db.Users.AsNoTracking()
            .OrderBy(u => u.UserName)
            .Select(u => new { u.Id, u.UserName, u.Email })
            .ToListAsync(cancellationToken);

        var roles = await (
                from userRole in db.UserRoles.AsNoTracking()
                join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                select new { userRole.UserId, role.Name })
            .ToListAsync(cancellationToken);

        var rolesByUser = roles.ToLookup(r => r.UserId, r => r.Name ?? string.Empty);
        return users
            .Select(u => new UserSummary(
                u.Id,
                u.UserName ?? string.Empty,
                u.Email ?? string.Empty,
                [.. rolesByUser[u.Id].Order(StringComparer.Ordinal)]))
            .ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetUserNamesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().Select(id => id.ToString()).ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var users = await db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.UserName })
            .ToListAsync(cancellationToken);

        return users.ToDictionary(u => Guid.Parse(u.Id), u => u.UserName ?? string.Empty);
    }
}
