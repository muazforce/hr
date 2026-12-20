namespace socihr_backend.Models;

public class SecurityAudit
{
    public Guid AuditID { get; set; }
    public Guid UserID { get; set; }
    public string Username { get; set; } = "";
    public string Action { get; set; } = "";
    public string Details { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
