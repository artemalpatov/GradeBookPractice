namespace GradeBook.Domain;

public class UserService
{
    private readonly IUserRepository _users;
    public UserService(IUserRepository users) => _users = users;

    public async Task<IReadOnlyList<User>> GetAllAsync(User actor)
    {
        RequireAdmin(actor);
        return await _users.GetAllAsync();
    }

    public async Task CreateAsync(User actor, User user)
    {
        RequireAdmin(actor);
        await EnsureEmailFreeAsync(user);
        await _users.AddAsync(user);
    }

    public async Task UpdateAsync(User actor, User user)
    {
        RequireAdmin(actor);
        await EnsureEmailFreeAsync(user);
        await _users.UpdateAsync(user);
    }

    public async Task DeleteAsync(User actor, User user)
    {
        RequireAdmin(actor);
        if (user.Id == actor.Id)
            throw new BusinessRuleException("You cannot delete your own account.");
        await _users.DeleteAsync(user);
    }

    private static void RequireAdmin(User actor)
    {
        if (!actor.CanManageUsers)
            throw new BusinessRuleException("Only an administrator can manage users.");
    }

    private async Task EnsureEmailFreeAsync(User user)
    {
        var existing = await _users.GetByEmailAsync(user.Email);
        if (existing is not null && existing.Id != user.Id)
            throw new BusinessRuleException("Email is already in use.");
    }
}