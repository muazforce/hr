namespace socihr_backend.Contracts;

public record CreateUserRequest(string Username, string Password, string Role, Guid? DepartmentID);
public record UpdateUserRequest(string? Username, string? Password, Guid? DepartmentID);
