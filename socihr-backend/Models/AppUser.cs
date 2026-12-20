namespace socihr_backend.Models;

public class AppUser
{
    public Guid UserID { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "DeptAdmin";
    public Guid? DepartmentID { get; set; }

    public string? TotpSecret { get; set; }
    public bool TwoFactorEnabled { get; set; } = false;

    public int FailedLoginAttempts { get; set; } = 0;
    public DateTime? LockoutEnd { get; set; }

    public Department? Department { get; set; }
}