namespace socihr_backend.Contracts;

public record StaffRequest(string FullName, string? Department, string? Position, string StaffType = "Permanent");
