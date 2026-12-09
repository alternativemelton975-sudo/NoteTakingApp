using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoteTakingApp.Models;
using NoteTakingApp.Services;

namespace NoteTakingApp.Pages;

/// <summary>Handles the server-rendered notes page.</summary>
public sealed class IndexModel : PageModel
{
    private readonly INoteService _noteService;

    /// <summary>Creates the page model.</summary>
    public IndexModel(INoteService noteService)
    {
        _noteService = noteService;
    }

    /// <summary>Notes rendered by the page.</summary>
    public IReadOnlyList<NoteResponse> Notes { get; private set; } = [];

    /// <summary>Title submitted through a note form.</summary>
    [BindProperty]
    public string Title { get; set; } = string.Empty;

    /// <summary>Body submitted through a note form.</summary>
    [BindProperty]
    public string NoteContent { get; set; } = string.Empty;

    /// <summary>Status notice supplied in the query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Notice { get; set; }

    /// <summary>Loads notes for the page.</summary>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Notes = await _noteService.GetAllAsync(cancellationToken);
    }

    /// <summary>Creates a note.</summary>
    public async Task<IActionResult> OnPostCreateAsync(
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            return RedirectToPage(new { notice = "Title is required" });
        }

        if (!IsLengthValid())
        {
            return RedirectToPage(new { notice = "Note is too long" });
        }

        await _noteService.CreateAsync(
            new CreateNoteRequest
            {
                Title = Title,
                Content = NoteContent
            },
            cancellationToken);

        return RedirectToPage(new { notice = "Note saved" });
    }

    /// <summary>Updates a note.</summary>
    public async Task<IActionResult> OnPostEditAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            return RedirectToPage(new { notice = "Title is required" });
        }

        if (!IsLengthValid())
        {
            return RedirectToPage(new { notice = "Note is too long" });
        }

        await _noteService.UpdateAsync(
            id,
            new UpdateNoteRequest
            {
                Title = Title,
                Content = NoteContent
            },
            cancellationToken);

        return RedirectToPage(new { notice = "Note updated" });
    }

    /// <summary>Deletes a note.</summary>
    public async Task<IActionResult> OnPostDeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _noteService.DeleteAsync(id, cancellationToken);
        return RedirectToPage(new { notice = "Note deleted" });
    }

    private bool IsLengthValid() =>
        Title.Length <= 200 && NoteContent.Length <= 20000;
}
