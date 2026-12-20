namespace socihr_backend.Models;

public class Engagement
{
    public Guid EngagementID { get; set; }
    public Guid SessionID { get; set; }
    public Guid PostID { get; set; }
    public Guid StaffID { get; set; }
    public string Status { get; set; } = "Missed";
    public bool IsLiked { get; set; } = false;
    public bool IsCommented { get; set; } = false;
    public bool IsShared { get; set; } = false;
    public string? Reason { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public MonitoringSession? Session { get; set; }
    public SessionPost? Post { get; set; }
    public Staff? Staff { get; set; }
}
