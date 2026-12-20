namespace socihr_backend.Contracts;

public record LoginRequest(string Username, string Password);
public record Verify2FARequest(string PendingToken, string Code);
public record TwoFactorCodeRequest(string Code);
