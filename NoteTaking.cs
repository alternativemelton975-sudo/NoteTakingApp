using System.Text.Json;
using NoteTakingApp.Models;
using NoteTakingApp.Services;

namespace NoteTakingApp;

/// <summary>Stores notes as JSON in the application data directory.</summary>
public sealed class NoteTaking : INoteService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly string _notesFilePath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Creates the note store using the application's content root.</summary>
    public NoteTaking(IWebHostEnvironment environment)
    {
        _notesFilePath = Path.Combine(
            environment.ContentRootPath,
            "App_Data",
            "notes.json");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NoteResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var notes = await LoadAsync(cancellationToken);
            return notes
                .OrderByDescending(note => note.UpdatedAt)
                .Select(ToResponse)
                .ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<NoteResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var note = (await LoadAsync(cancellationToken))
                .FirstOrDefault(candidate => candidate.Id == id);
            return note is null ? null : ToResponse(note);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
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
                request.Content,
                now,
                now);

            notes.Add(note);
            await SaveAsync(notes, cancellationToken);
            return ToResponse(note);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<NoteResponse?> UpdateAsync(
        Guid id,
        UpdateNoteRequest request,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var notes = await LoadAsync(cancellationToken);
            var index = notes.FindIndex(note => note.Id == id);
            if (index < 0)
            {
                return null;
            }

            var existing = notes[index];
            var updated = existing with
            {
                Title = request.Title.Trim(),
                Content = request.Content,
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

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var notes = await LoadAsync(cancellationToken);
            var removed = notes.RemoveAll(note => note.Id == id) > 0;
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
        if (!File.Exists(_notesFilePath))
        {
            return [];
        }

        var json = await File.ReadAllTextAsync(_notesFilePath, cancellationToken);
        return JsonSerializer.Deserialize<List<Note>>(json, JsonOptions) ?? [];
    }

    private async Task SaveAsync(
        List<Note> notes,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_notesFilePath)!;
        Directory.CreateDirectory(directory);

        var temporaryPath = _notesFilePath + ".tmp";
        var json = JsonSerializer.Serialize(notes, JsonOptions);
        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
        File.Move(temporaryPath, _notesFilePath, overwrite: true);
    }

    private static NoteResponse ToResponse(Note note) =>
        new(note.Id, note.Title, note.Content, note.CreatedAt, note.UpdatedAt);
}
