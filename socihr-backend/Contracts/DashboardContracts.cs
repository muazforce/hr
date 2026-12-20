using System.Text.Json;

namespace socihr_backend.Contracts;

public record CreateSnapshotRequest(string Name, string? FromDate, string? ToDate, string? Notes);
