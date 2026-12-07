using System.Security.Cryptography;
using System.Text;
using CELD.Application.User;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CELD.Api.Security;

public sealed class SessionService
{
    private readonly CELDDbContext _db;

    public SessionService(CELDDbContext db)
    {
        _db = db;
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(token)));
    }

    public async Task<string> CreateAsync(Guid userId)
    {
        var token = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var now = DateTime.UtcNow;

        var session = new UserSession
        {
            UserId = userId,
            TokenHash = HashToken(token),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddHours(8)
        };

        _db.UserSessions.Add(session);

        await _db.SaveChangesAsync();

        return token;
    }

    public async Task<User?> ValidateAsync(string token)
    {
        var hash = HashToken(token);
        var now = DateTime.UtcNow;

        var session = await _db.UserSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.TokenHash == hash &&
                x.RevokedAtUtc == null &&
                x.ExpiresAtUtc > now);

        if (session is null)
            return null;

        return await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == session.UserId);
    }

    public async Task RevokeAsync(string token)
    {
        var hash = HashToken(token);

        var session = await _db.UserSessions
            .FirstOrDefaultAsync(x =>
                x.TokenHash == hash &&
                x.RevokedAtUtc == null);

        if (session is null)
            return;

        session.RevokedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
    }
}
