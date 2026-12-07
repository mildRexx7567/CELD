namespace CELD.Application.User;

public sealed record LoginResponse(
    string Username,
    string Role,
    string? StudentNumber,
    string Token);
