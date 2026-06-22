namespace Amine.Zinc.Contracts;

public sealed record FolderDto(Guid Id, string UserId, string Name, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record NoteDto(
  Guid Id,
  string UserId,
  Guid FolderId,
  string Title,
  string RawText,
  string TitleSource,
  bool TitleApproved,
  string BreakdownStatus,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt
);

public sealed record NoteSegmentDto(
  Guid Id,
  Guid NoteId,
  string Source,
  string Text,
  DateTimeOffset CreatedAt
);

public sealed record TaskDto(
  Guid Id,
  Guid NoteId,
  int LocalOrder,
  string Title,
  string Detail,
  int DurationMinutes,
  DateTimeOffset SuggestedStart,
  string Priority,
  int[] DependsOn,
  bool Accepted,
  string? GcalEventId,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt
);

public sealed record CreateNoteRequest(string Text, string Source = "typed", Guid? FolderId = null);

public sealed record AppendSegmentRequest(string Text, string Source = "typed");

public sealed record AutoTitleResponse(string Title, string? SuggestedFolder);

public sealed record SmartMergeResponse(bool ShouldSuggestMerge, Guid? TargetNoteId, string Reason);

public sealed record BreakdownResponse(string PlanSummary, IReadOnlyList<TaskDto> Tasks);

public sealed record UpdateTaskRequest(
  string? Title,
  string? Detail,
  int? DurationMinutes,
  DateTimeOffset? SuggestedStart,
  string? Priority,
  bool? Accepted
);

public sealed record SyncGcalRequest(IReadOnlyList<Guid> TaskIds);

public sealed record SyncGcalResponse(IReadOnlyList<TaskDto> Tasks, string Status);
