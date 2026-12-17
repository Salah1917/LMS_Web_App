using Lms.Modules.Users.Domain;
using Lms.SharedKernel.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Users.Data;

public interface IUsersRepository
{
    Task<UserProfile?> FindProfileAsync(
        Guid userId,
        bool includeRoles,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<UserProfile> Items, int TotalCount)> QueryUsersAsync(
        string? role,
        AccountStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<InstructorProfile?> FindInstructorProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task AddAsync<T>(T entity, CancellationToken cancellationToken) where T : class;

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class UsersRepository(UsersDbContext db) : IUsersRepository
{
    public Task<UserProfile?> FindProfileAsync(
        Guid userId,
        bool includeRoles,
        CancellationToken cancellationToken)
    {
        IQueryable<UserProfile> query = db.Profiles;
        if (includeRoles)
        {
            query = query.Include(profile => profile.Roles);
        }

        return query.FirstOrDefaultAsync(profile => profile.Id == userId, cancellationToken);
    }

    public async Task<(IReadOnlyList<UserProfile> Items, int TotalCount)> QueryUsersAsync(
        string? role,
        AccountStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        IQueryable<UserProfile> query = db.Profiles.Include(profile => profile.Roles);

        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(profile => profile.Roles.Any(existing => existing.Role == role));
        }

        if (status is not null)
        {
            query = query.Where(profile => profile.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(profile => profile.Email.Contains(term) || profile.FullName.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(profile => profile.CreatedAt)
            .ThenByDescending(profile => profile.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<InstructorProfile?> FindInstructorProfileAsync(Guid userId, CancellationToken cancellationToken) =>
        db.InstructorProfiles.FirstOrDefaultAsync(profile => profile.Id == userId, cancellationToken);

    public Task AddAsync<T>(T entity, CancellationToken cancellationToken) where T : class =>
        db.Set<T>().AddAsync(entity, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}