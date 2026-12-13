using System.Net;
using NoteTakingApp.Models;
using NoteTakingApp.Services;

namespace NoteTakingApp;

/// <summary>Maps the browser-facing notes interface.</summary>
public static class NotePages
{
    /// <summary>Registers all C#-rendered note pages and form handlers.</summary>
    public static WebApplication MapNotePages(this WebApplication app)
    {
        app.MapGet("/", async (
            HttpRequest request,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            var notes = await service.GetAllAsync(cancellationToken);
            var notice = request.Query["notice"].ToString();

            return Results.Content(
                RenderPage(notes, notice),
                "text/html",
                System.Text.Encoding.UTF8);
        });

        app.MapPost("/notes", async (
            HttpRequest request,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            var form = await request.ReadFormAsync(cancellationToken);
            var title = form["title"].ToString();
            var content = form["content"].ToString();

            if (!Validate(title, content, out var notice))
            {
                return Results.Redirect($"/?notice={Uri.EscapeDataString(notice)}");
            }

            await service.CreateAsync(
                new CreateNoteRequest { Title = title, Content = content },
                cancellationToken);

            return Results.Redirect("/?notice=Note%20saved");
        });

        app.MapPost("/notes/{id:guid}/edit", async (
            Guid id,
            HttpRequest request,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            var form = await request.ReadFormAsync(cancellationToken);
            var title = form["title"].ToString();
            var content = form["content"].ToString();

            if (!Validate(title, content, out var notice))
            {
                return Results.Redirect($"/?notice={Uri.EscapeDataString(notice)}");
            }

            await service.UpdateAsync(
                id,
                new UpdateNoteRequest { Title = title, Content = content },
                cancellationToken);

            return Results.Redirect("/?notice=Note%20updated");
        });

        app.MapPost("/notes/{id:guid}/delete", async (
            Guid id,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            await service.DeleteAsync(id, cancellationToken);
            return Results.Redirect("/?notice=Note%20deleted");
        });

        return app;
    }

    private static bool Validate(
        string title,
        string content,
        out string notice)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            notice = "Title is required";
            return false;
        }

        if (title.Length > 200 || content.Length > 20000)
        {
            notice = "Note is too long";
            return false;
        }

        notice = string.Empty;
        return true;
    }

    private static string RenderPage(
        IReadOnlyList<NoteResponse> notes,
        string notice)
    {
        var status = string.IsNullOrWhiteSpace(notice)
            ? string.Empty
            : $"<p class=\"status\" role=\"status\">{Encode(notice)}</p>";

        var cards = notes.Count == 0
            ? "<p class=\"empty\">No notes yet. Create your first note.</p>"
            : string.Join(Environment.NewLine, notes.Select(RenderCard));

        return $$"""
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="color-scheme" content="light dark">
  <title>Notes</title>
  <style>
    :root { font: 16px/1.5 system-ui, sans-serif; color: #20252b; background: #f3f5f7; }
    * { box-sizing: border-box; }
    body { margin: 0; }
    main { width: min(980px, 100% - 32px); margin: 36px auto; }
    h1 { margin-bottom: 4px; }
    .muted, .status, .note time { color: #66717d; }
    .layout { display: grid; grid-template-columns: minmax(260px, 0.8fr) 1.2fr; gap: 24px; margin-top: 24px; }
    form, .note { background: white; border: 1px solid #dfe4e8; border-radius: 12px; padding: 20px; }
    label { display: block; font-weight: 600; margin: 12px 0 5px; }
    input, textarea, button { font: inherit; }
    input, textarea { width: 100%; padding: 10px; border: 1px solid #cbd2d9; border-radius: 7px; }
    textarea { min-height: 180px; resize: vertical; }
    button { cursor: pointer; border: 0; border-radius: 7px; padding: 9px 13px; background: #245fce; color: white; }
    button.danger { background: #a52b32; }
    .actions { display: flex; gap: 8px; margin-top: 14px; }
    #notes { display: grid; gap: 12px; align-content: start; }
    .note h2 { font-size: 1.1rem; margin: 0; overflow-wrap: anywhere; }
    .note p { white-space: pre-wrap; overflow-wrap: anywhere; }
    .note time { display: block; font-size: .85rem; }
    .empty { padding: 24px; text-align: center; border: 1px dashed #aeb8c2; border-radius: 12px; color: #66717d; }
    details { border-top: 1px solid #dfe4e8; margin-top: 14px; padding-top: 14px; }
    summary { cursor: pointer; font-weight: 600; color: #245fce; }
    @media (max-width: 700px) { .layout { grid-template-columns: 1fr; } }
    @media (prefers-color-scheme: dark) {
      :root { color: #e8edf2; background: #161a1e; }
      form, .note { background: #22282e; border-color: #3a434c; }
      input, textarea { color: inherit; background: #161a1e; border-color: #56616c; }
      .muted, .status, .note time { color: #aab4be; }
      details { border-color: #3a434c; }
    }
  </style>
</head>
<body>
  <main>
    <h1>My notes</h1>
    <p class="muted">Notes are saved on this server and remain available after restart.</p>
    {{status}}
    <div class="layout">
      <form action="/notes" method="post">
        <h2>New note</h2>
        <label for="title">Title</label>
        <input id="title" name="title" maxlength="200" required>
        <label for="content">Note</label>
        <textarea id="content" name="content" maxlength="20000" placeholder="Write your note..."></textarea>
        <div class="actions">
          <button type="submit">Save note</button>
        </div>
      </form>
      <section id="notes" aria-label="Saved notes">
        {{cards}}
      </section>
    </div>
  </main>
</body>
</html>
""";
    }

    private static string RenderCard(NoteResponse note)
    {
        var id = note.Id.ToString();
        var title = Encode(note.Title);
        var content = Encode(note.Content);
        var updated = Encode(note.UpdatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt"));

        return $$"""
<article class="note">
  <h2>{{title}}</h2>
  <p>{{content}}</p>
  <time>Updated {{updated}}</time>
  <details>
    <summary>Edit</summary>
    <form action="/notes/{{id}}/edit" method="post">
      <label for="title-{{id}}">Title</label>
      <input id="title-{{id}}" name="title" maxlength="200" required value="{{title}}">
      <label for="content-{{id}}">Note</label>
      <textarea id="content-{{id}}" name="content" maxlength="20000">{{content}}</textarea>
      <div class="actions">
        <button type="submit">Update note</button>
      </div>
    </form>
  </details>
  <form action="/notes/{{id}}/delete" method="post" class="actions">
    <button class="danger" type="submit">Delete</button>
  </form>
</article>
""";
    }

    private static string Encode(string value) =>
        WebUtility.HtmlEncode(value ?? string.Empty);
}
