using Amine.Zinc.Contracts;

namespace Amine.Zinc;

public sealed class Store
{
  private readonly object _lock = new();
  private readonly Dictionary<Guid, FolderDto> _folders = new();
  private readonly Dictionary<Guid, NoteDto> _notes = new();
  private readonly Dictionary<Guid, List<NoteSegmentDto>> _segmentsByNote = new();
  private readonly Dictionary<Guid, TaskDto> _tasks = new();

  public FolderDto EnsureScratch(string userId)
  {
    lock (_lock)
    {
      var existing = _folders.Values.FirstOrDefault(folder => folder.UserId == userId && folder.Name == "scratch");
      if (existing is not null)
      {
        return existing;
      }

      var now = DateTimeOffset.UtcNow;
      var folder = new FolderDto(Guid.NewGuid(), userId, "scratch", now, now);
      _folders[folder.Id] = folder;
      return folder;
    }
  }

  public IReadOnlyList<FolderDto> ListFolders(string userId)
  {
    EnsureScratch(userId);
    lock (_lock)
    {
      return _folders.Values
        .Where(folder => folder.UserId == userId)
        .OrderBy(folder => folder.Name == "scratch" ? 0 : 1)
        .ThenBy(folder => folder.Name)
        .ToList();
    }
  }

  public NoteDto CreateNote(string userId, CreateNoteRequest request)
  {
    var folder = request.FolderId is { } folderId && _folders.TryGetValue(folderId, out var selectedFolder)
      ? selectedFolder
      : EnsureScratch(userId);

    var now = DateTimeOffset.UtcNow;
    var note = new NoteDto(
      Guid.NewGuid(),
      userId,
      folder.Id,
      "Untitled",
      request.Text,
      "untitled",
      false,
      "not_started",
      now,
      now
    );

    var segment = new NoteSegmentDto(Guid.NewGuid(), note.Id, request.Source, request.Text, now);

    lock (_lock)
    {
      _notes[note.Id] = note;
      _segmentsByNote[note.Id] = [segment];
    }

    return note;
  }

  public IReadOnlyList<NoteDto> ListNotes(string userId)
  {
    lock (_lock)
    {
      return _notes.Values
        .Where(note => note.UserId == userId)
        .OrderByDescending(note => note.UpdatedAt)
        .ToList();
    }
  }

  public NoteDto? GetNote(string userId, Guid noteId)
  {
    lock (_lock)
    {
      return _notes.TryGetValue(noteId, out var note) && note.UserId == userId ? note : null;
    }
  }

  public IReadOnlyList<NoteSegmentDto> ListSegments(string userId, Guid noteId)
  {
    lock (_lock)
    {
      if (!_notes.TryGetValue(noteId, out var note) || note.UserId != userId)
      {
        return [];
      }

      return _segmentsByNote.GetValueOrDefault(noteId, []).OrderBy(segment => segment.CreatedAt).ToList();
    }
  }

  public NoteDto? AppendSegment(string userId, Guid noteId, AppendSegmentRequest request)
  {
    lock (_lock)
    {
      if (!_notes.TryGetValue(noteId, out var note) || note.UserId != userId)
      {
        return null;
      }

      var now = DateTimeOffset.UtcNow;
      var segment = new NoteSegmentDto(Guid.NewGuid(), noteId, request.Source, request.Text, now);
      _segmentsByNote.GetValueOrDefault(noteId, []).Add(segment);

      var updated = note with
      {
        RawText = $"{note.RawText}\n\n{request.Text}",
        UpdatedAt = now,
        BreakdownStatus = "not_started"
      };
      _notes[noteId] = updated;
      return updated;
    }
  }

  public NoteDto? ApplyTitle(string userId, Guid noteId, string title)
  {
    lock (_lock)
    {
      if (!_notes.TryGetValue(noteId, out var note) || note.UserId != userId)
      {
        return null;
      }

      var updated = note with { Title = title, TitleSource = "llm", UpdatedAt = DateTimeOffset.UtcNow };
      _notes[noteId] = updated;
      return updated;
    }
  }

  public IReadOnlyList<TaskDto>? ReplaceTasks(string userId, Guid noteId, IReadOnlyList<TaskDto> tasks)
  {
    lock (_lock)
    {
      if (!_notes.TryGetValue(noteId, out var note) || note.UserId != userId)
      {
        return null;
      }

      foreach (var existing in _tasks.Values.Where(task => task.NoteId == noteId).Select(task => task.Id).ToList())
      {
        _tasks.Remove(existing);
      }

      foreach (var task in tasks)
      {
        _tasks[task.Id] = task;
      }

      _notes[noteId] = note with { BreakdownStatus = "done", UpdatedAt = DateTimeOffset.UtcNow };
      return tasks;
    }
  }

  public TaskDto? UpdateTask(string userId, Guid taskId, UpdateTaskRequest request)
  {
    lock (_lock)
    {
      if (!_tasks.TryGetValue(taskId, out var task))
      {
        return null;
      }

      if (!_notes.TryGetValue(task.NoteId, out var note) || note.UserId != userId)
      {
        return null;
      }

      var updated = task with
      {
        Title = request.Title ?? task.Title,
        Detail = request.Detail ?? task.Detail,
        DurationMinutes = request.DurationMinutes ?? task.DurationMinutes,
        SuggestedStart = request.SuggestedStart ?? task.SuggestedStart,
        Priority = request.Priority ?? task.Priority,
        Accepted = request.Accepted ?? task.Accepted,
        UpdatedAt = DateTimeOffset.UtcNow
      };
      _tasks[taskId] = updated;
      return updated;
    }
  }

  public IReadOnlyList<TaskDto> MarkSynced(string userId, IReadOnlyList<Guid> taskIds)
  {
    lock (_lock)
    {
      var synced = new List<TaskDto>();
      foreach (var taskId in taskIds)
      {
        if (!_tasks.TryGetValue(taskId, out var task))
        {
          continue;
        }

        if (!_notes.TryGetValue(task.NoteId, out var note) || note.UserId != userId || !task.Accepted)
        {
          continue;
        }

        var updated = task with
        {
          GcalEventId = $"mock-gcal-{task.Id:N}",
          UpdatedAt = DateTimeOffset.UtcNow
        };
        _tasks[taskId] = updated;
        synced.Add(updated);
      }

      return synced;
    }
  }
}
