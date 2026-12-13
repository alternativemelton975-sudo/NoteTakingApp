using System.Text.Json;
using NoteTakingApp.Models;
using NoteTakingApp.Services;

namespace NoteTakingApp;

public sealed class NoteTaking : INoteService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };

    private readonly string _notesFilePath;
    private readonly ILogger<NoteTaking> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public NoteTaking(
        IWebHostEnvironment environment,
        ILogger<NoteTaking> logger)
    {
        _logger = logger;

        string dataDirectory = Path.Combine(
            environment.ContentRootPath,
            "App_Data");

        Directory.CreateDirectory(dataDirectory);

        _notesFilePath = Path.Combine(
            dataDirectory,
            "notes.json");
    }

    public async Task<IReadOnlyList<NoteResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var notes = await LoadAsync(cancellationToken);

            return notes
                .OrderByDescending(n => n.UpdatedAt)
                .Select(ToResponse)
                .ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<NoteResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var note = (await LoadAsync(cancellationToken))
                .FirstOrDefault(n => n.Id == id);

            return note is null ? null : ToResponse(note);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<NoteResponse> CreateAsync(
        CreateNoteRequest request,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var notes = await LoadAsync(cancellationToken);

            var now = DateTimeOffset.UtcNow;

            var note = new Note(
                Guid.NewGuid(),
                request.Title.Trim(),
                request.Content ?? string.Empty,
                now,
                now);

            notes.Add(note);

            await SaveAsync(notes, cancellationToken);

            _logger.LogInformation(
                "Created note {Id}",
                note.Id);

            return ToResponse(note);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<NoteResponse?> UpdateAsync(
        Guid id,
        UpdateNoteRequest request,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var notes = await LoadAsync(cancellationToken);

            int index = notes.FindIndex(n => n.Id == id);

            if (index < 0)
            {
                return null;
            }

            var existing = notes[index];

            var updated = existing with
            {
                Title = request.Title.Trim(),
                Content = request.Content ?? string.Empty,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            notes[index] = updated;

            await SaveAsync(notes, cancellationToken);

            return ToResponse(updated);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var notes = await LoadAsync(cancellationToken);

            bool removed = notes.RemoveAll(
                n => n.Id == id) > 0;

            if (removed)
            {
                await SaveAsync(notes, cancellationToken);
            }

            return removed;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<Note>> LoadAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(_notesFilePath))
            {
                return new List<Note>();
            }

            string json = await File.ReadAllTextAsync(
                _notesFilePath,
                cancellationToken);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<Note>();
            }

            return JsonSerializer.Deserialize<List<Note>>(
                       json,
                       JsonOptions)
                   ?? new List<Note>();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to load notes.");

            return new List<Note>();
        }
    }

    private async Task SaveAsync(
        List<Note> notes,
        CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(
            notes,
            JsonOptions);

        await File.WriteAllTextAsync(
            _notesFilePath,
            json,
            cancellationToken);

        _logger.LogInformation(
            "Saved {Count} notes to {Path}",
            notes.Count,
            _notesFilePath);
    }

    private static NoteResponse ToResponse(Note note) =>
        new(
            note.Id,
            note.Title,
            note.Content,
            note.CreatedAt,
            note.UpdatedAt);
}