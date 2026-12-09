using NoteTakingApp.Models;

namespace NoteTakingApp.Services;

/// <summary>Provides persistent note operations.</summary>
public interface INoteService
{
    /// <summary>Gets all notes, ordered by most recently updated.</summary>
    Task<IReadOnlyList<NoteResponse>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Gets one note, or null when it does not exist.</summary>
    Task<NoteResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Creates and saves a note.</summary>
    Task<NoteResponse> CreateAsync(
        CreateNoteRequest request,
        CancellationToken cancellationToken);

    /// <summary>Updates a note, or returns null when it does not exist.</summary>
    Task<NoteResponse?> UpdateAsync(
        Guid id,
        UpdateNoteRequest request,
        CancellationToken cancellationToken);

    /// <summary>Deletes a note and reports whether it existed.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
