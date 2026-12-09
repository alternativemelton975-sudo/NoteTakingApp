namespace NoteTakingApp.Models;

internal sealed record Note(
    Guid Id,
    string Title,
    string Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
