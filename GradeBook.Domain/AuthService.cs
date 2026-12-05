namespace GradeBook.Domain;

// AuthService is responsible for authenticating users and restoring their sessions.
public class AuthService
{
    private readonly IUserRepository _users;
    public AuthService(IUserRepository users) => _users = users;

    /// <returns>User is found and credentials are valid, otherwise null.</returns>
    public async Task<User?> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return null;

        var user = await _users.GetByEmailAsync(email);
        return user is not null && PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
    }

    /// <summary>Autologin by saved email.</summary>
    public Task<User?> RestoreAsync(string email) => _users.GetByEmailAsync(email);
}