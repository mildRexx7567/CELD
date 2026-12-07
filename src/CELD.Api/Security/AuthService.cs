using CELD.Application.User;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CELD.Api.Security;

public sealed class AuthService
{
    private readonly CELDDbContext _db;
    private readonly PasswordService _passwords;
    private readonly SessionService _sessions;

    public AuthService(
        CELDDbContext db,
        PasswordService passwords,
        SessionService sessions)
    {
        _db = db;
        _passwords = passwords;
        _sessions = sessions;
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
            return null;

        var user = await _db.Users
            .FirstOrDefaultAsync(x =>
                x.Username == request.Username);

        if (user is null ||
            !_passwords.Verify(user, request.Password))
            return null;

        var token = await _sessions.CreateAsync(user.Id);

        return new LoginResponse(
            user.Username,
            user.Role.ToString(),
            user.StudentNumber,
            token);
    }
}
