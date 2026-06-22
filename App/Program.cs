using Amine.Zinc;
using Amine.Zinc.Auth;
using Amine.Zinc.Contracts;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Store>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
  options.SwaggerDoc("v1", new OpenApiInfo
  {
    Title = "amine.zinc",
    Version = "v1",
    Description = "AtomiCloud backend contracts for the Amine MVP."
  });
  options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
  {
    Description = "JWT Authorization header using the Bearer scheme.",
    Name = "Authorization",
    In = ParameterLocation.Header,
    Type = SecuritySchemeType.ApiKey,
    Scheme = "Bearer"
  });
  options.AddSecurityRequirement(new OpenApiSecurityRequirement
  {
    {
      new OpenApiSecurityScheme
      {
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
        Scheme = "oauth2",
        Name = "Bearer",
        In = ParameterLocation.Header
      },
      []
    }
  });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
  options.SwaggerEndpoint("/swagger/v1/swagger.json", "V1");
});

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "amine.zinc" }));

var api = app.MapGroup("/api/v1");

api.MapGet("/folders", (HttpRequest request, Store store) =>
{
  var user = CurrentUser.FromRequest(request);
  return Results.Ok(store.ListFolders(user.Id));
});

api.MapPost("/notes", (HttpRequest request, Store store, CreateNoteRequest body) =>
{
  var user = CurrentUser.FromRequest(request);
  var note = store.CreateNote(user.Id, body);
  return Results.Created($"/api/v1/notes/{note.Id}", note);
});

api.MapGet("/notes", (HttpRequest request, Store store) =>
{
  var user = CurrentUser.FromRequest(request);
  return Results.Ok(store.ListNotes(user.Id));
});

api.MapGet("/notes/{noteId:guid}", (HttpRequest request, Store store, Guid noteId) =>
{
  var user = CurrentUser.FromRequest(request);
  var note = store.GetNote(user.Id, noteId);
  return note is null ? Results.NotFound() : Results.Ok(note);
});

api.MapGet("/notes/{noteId:guid}/segments", (HttpRequest request, Store store, Guid noteId) =>
{
  var user = CurrentUser.FromRequest(request);
  return Results.Ok(store.ListSegments(user.Id, noteId));
});

api.MapPost("/notes/{noteId:guid}/segments", (HttpRequest request, Store store, Guid noteId, AppendSegmentRequest body) =>
{
  var user = CurrentUser.FromRequest(request);
  var note = store.AppendSegment(user.Id, noteId, body);
  return note is null ? Results.NotFound() : Results.Ok(note);
});

api.MapPost("/notes/{noteId:guid}/auto-title", (HttpRequest request, Store store, Guid noteId) =>
{
  var user = CurrentUser.FromRequest(request);
  var note = store.GetNote(user.Id, noteId);
  if (note is null)
  {
    return Results.NotFound();
  }

  var title = MockTitle(note.RawText);
  store.ApplyTitle(user.Id, noteId, title);
  return Results.Ok(new AutoTitleResponse(title, null));
});

api.MapPost("/notes/{noteId:guid}/smart-merge", (HttpRequest request, Store store, Guid noteId) =>
{
  var user = CurrentUser.FromRequest(request);
  var note = store.GetNote(user.Id, noteId);
  if (note is null)
  {
    return Results.NotFound();
  }

  return Results.Ok(new SmartMergeResponse(false, null, "No strong match in mock mode."));
});

api.MapPost("/notes/{noteId:guid}/breakdown", (HttpRequest request, Store store, Guid noteId) =>
{
  var user = CurrentUser.FromRequest(request);
  var note = store.GetNote(user.Id, noteId);
  if (note is null)
  {
    return Results.NotFound();
  }

  var now = DateTimeOffset.UtcNow;
  var tasks = new List<TaskDto>
  {
    new(
      Guid.NewGuid(),
      noteId,
      1,
      $"Clarify {note.Title}",
      "Turn the captured idea into a sharper outcome and define what success looks like.",
      30,
      now.AddDays(1).Date.AddHours(10),
      "high",
      [],
      false,
      null,
      now,
      now
    ),
    new(
      Guid.NewGuid(),
      noteId,
      2,
      "Draft first action plan",
      "Write the first concrete sequence of steps, keeping each step small enough to schedule.",
      60,
      now.AddDays(1).Date.AddHours(11),
      "medium",
      [1],
      false,
      null,
      now,
      now
    )
  };

  store.ReplaceTasks(user.Id, noteId, tasks);
  return Results.Ok(new BreakdownResponse("Mock breakdown generated from the note.", tasks));
});

api.MapPatch("/tasks/{taskId:guid}", (HttpRequest request, Store store, Guid taskId, UpdateTaskRequest body) =>
{
  var user = CurrentUser.FromRequest(request);
  var task = store.UpdateTask(user.Id, taskId, body);
  return task is null ? Results.NotFound() : Results.Ok(task);
});

api.MapPost("/tasks/sync-gcal", (HttpRequest request, Store store, SyncGcalRequest body) =>
{
  var user = CurrentUser.FromRequest(request);
  var tasks = store.MarkSynced(user.Id, body.TaskIds);
  return Results.Ok(new SyncGcalResponse(tasks, "mock_synced"));
});

app.Run();

static string MockTitle(string text)
{
  var words = text
    .Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Take(6)
    .ToArray();
  return words.Length == 0 ? "Untitled" : string.Join(' ', words);
}
