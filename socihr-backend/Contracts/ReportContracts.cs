namespace socihr_backend.Contracts;

public class DepartmentStatDto
{
    public string Department { get; set; } = "No Department";
    public int StaffCount { get; set; }
    public int Likes { get; set; }
    public int Comments { get; set; }
    public int Shares { get; set; }
    public int Completed { get; set; }
    public int Missed { get; set; }
    public int Total { get; set; }
    public double Rate { get; set; }
    public List<StaffPerformanceDto> Top5 { get; set; } = new();
    public List<StaffPerformanceDto> AllStaff { get; set; } = new();
}

public class StaffPerformanceDto
{
    public int Rank { get; set; }
    public Guid StaffID { get; set; }
    public string FullName { get; set; } = "";
    public string Department { get; set; } = "No Department";
    public string Position { get; set; } = "Staff";
    public string Status { get; set; } = "Active";
    public int Likes { get; set; }
    public int Comments { get; set; }
    public int Shares { get; set; }
    public int Completed { get; set; }
    public int Missed { get; set; }
    public int Total { get; set; }
    public double CompletionRate { get; set; }
}

public class PlatformStatDto
{
    public string Platform { get; set; } = "";
    public int Completed { get; set; }
    public int Missed { get; set; }
    public int Total { get; set; }
    public double Rate { get; set; }
}

public class CompanyStatDto
{
    public string Company { get; set; } = "";
    public int Likes { get; set; }
    public int Comments { get; set; }
    public int Shares { get; set; }
    public int Completed { get; set; }
    public int Missed { get; set; }
    public int Total { get; set; }
    public double Rate { get; set; }
}

public class DailyStatDto
{
    public DateOnly Date { get; set; }
    public int SessionCount { get; set; }
    public int Completed { get; set; }
    public int Missed { get; set; }
    public int Total { get; set; }
    public double Rate { get; set; }
}

public record CustomExcelReportRequest(
    DateTime? DateFrom,
    DateTime? DateTo,
    bool IncludeSummaryCards = true,
    bool IncludeStaffRanking = true,
    bool IncludePlatformCompany = true,
    bool IncludeDaily = true,
    bool IncludeStaffTable = true,
    bool IncludeMonitoringSessions = true,
    bool IncludeReasonColumn = true,
    bool IncludeStaffPosition = true,
    List<string>? Departments = null
);
