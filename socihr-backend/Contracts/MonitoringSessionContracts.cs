namespace socihr_backend.Contracts;

public record PostRequest(Guid PlatformID, string PostLink);
public record CreateSessionRequest(DateOnly SessionDate, List<PostRequest> Posts, List<Guid>? CompanyIDs);
public record UpdatePostLinkRequest(string? PostLink);
public record AddStaffToSessionRequest(List<Guid> StaffIds);
public record UpdateSessionRequest(DateOnly SessionDate, List<Guid>? CompanyIDs, List<Guid>? PlatformIDs);
public record MultiSessionReportRequest(List<Guid> SessionIDs);
public record CustomReportRequest(
    List<Guid> SessionIDs,
    DateTime? DateFrom,
    DateTime? DateTo,
    bool IncludeSummaryCards = true,
    bool IncludeMonitoringTable = true,
    bool IncludeReasonColumn = true,
    bool IncludeStaffPosition = true,
    bool IncludeStaffRanking = true,
    bool IncludePerformanceStaff = true,
    List<Guid>? SelectedCompanyIDs = null,
    List<Guid>? SelectedPlatformIDs = null
);
