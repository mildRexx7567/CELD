namespace CELD.Application.User;

public sealed record LoginRequest(
    string Username,
    string Password);
