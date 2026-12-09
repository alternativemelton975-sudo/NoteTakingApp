using System.ComponentModel.DataAnnotations;

namespace NoteTakingApp.Models;

/// <summary>Fields used to create a note.</summary>
public sealed record CreateNoteRequest
{
    /// <summary>The note title.</summary>
    [Required, StringLength(200)]
    public string Title { get; init; } = string.Empty;

    /// <summary>The note body.</summary>
    [Required(AllowEmptyStrings = true), StringLength(20000)]
    public string Content { get; init; } = string.Empty;
}

/// <summary>Fields used to update an existing note.</summary>
public sealed record UpdateNoteRequest
{
    /// <summary>The note title.</summary>
    [Required, StringLength(200)]
    public string Title { get; init; } = string.Empty;

    /// <summary>The note body.</summary>
    [Required(AllowEmptyStrings = true), StringLength(20000)]
    public string Content { get; init; } = string.Empty;
}

/// <summary>A saved note returned by the API.</summary>
public sealed record NoteResponse(
    Guid Id,
    string Title,
    string Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
