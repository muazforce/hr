namespace socihr_backend.Contracts;

public record UpdateStatusRequest(string Status);
public record UpdateActionRequest(string Action, bool Value);
public record UpdateReasonRequest(string? Reason);
public record BulkUpdateRequest(List<Guid> EngagementIDs, string Status);
