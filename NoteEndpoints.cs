using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using NoteTakingApp.Models;
using NoteTakingApp.Services;

namespace NoteTakingApp.Endpoints;

/// <summary>Maps the HTTP endpoints for saved notes.</summary>
public static class NoteEndpoints
{
    /// <summary>Registers the create, read, update, and delete note endpoints.</summary>
    public static WebApplication MapNotesEndpoints(this WebApplication app)
    {
        var notes = app.MapGroup("/api/notes");

        notes.MapGet("/", async (
            INoteService service,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.GetAllAsync(cancellationToken)))
            .WithName("GetNotes")
            .WithSummary("List saved notes")
            .WithDescription("Returns all saved notes, most recently updated first.");

        notes.MapGet("/{id:guid}", async Task<Results<Ok<NoteResponse>, NotFound>> (
            Guid id,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            var note = await service.GetByIdAsync(id, cancellationToken);
            return note is null ? TypedResults.NotFound() : TypedResults.Ok(note);
        })
            .WithName("GetNote")
            .WithSummary("Get a saved note")
            .WithDescription("Returns a note by its ID.")
            .Produces<NoteResponse>()
            .Produces(StatusCodes.Status404NotFound);

        notes.MapPost("/", async Task<Results<Created<NoteResponse>, ValidationProblem>> (
            CreateNoteRequest request,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            var errors = Validate(request);
            if (errors.Count > 0)
            {
                return TypedResults.ValidationProblem(errors);
            }

            var note = await service.CreateAsync(request, cancellationToken);
            return TypedResults.Created($"/api/notes/{note.Id}", note);
        })
            .WithName("CreateNote")
            .WithSummary("Create a note")
            .WithDescription("Saves a new note and returns its location.")
            .Produces<NoteResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        notes.MapPut("/{id:guid}", async Task<Results<Ok<NoteResponse>, NotFound, ValidationProblem>> (
            Guid id,
            UpdateNoteRequest request,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            var errors = Validate(request);
            if (errors.Count > 0)
            {
                return TypedResults.ValidationProblem(errors);
            }

            var note = await service.UpdateAsync(id, request, cancellationToken);
            return note is null ? TypedResults.NotFound() : TypedResults.Ok(note);
        })
            .WithName("UpdateNote")
            .WithSummary("Update a note")
            .WithDescription("Replaces the title and body of a saved note.")
            .Produces<NoteResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        notes.MapDelete("/{id:guid}", async Task<Results<NoContent, NotFound>> (
            Guid id,
            INoteService service,
            CancellationToken cancellationToken) =>
        {
            var removed = await service.DeleteAsync(id, cancellationToken);
            return removed ? TypedResults.NoContent() : TypedResults.NotFound();
        })
            .WithName("DeleteNote")
            .WithSummary("Delete a note")
            .WithDescription("Permanently removes a saved note.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }

    private static Dictionary<string, string[]> Validate<TRequest>(TRequest request)
    {
        var validationResults = new List<ValidationResult>();
        Validator.TryValidateObject(
            request!,
            new ValidationContext(request!),
            validationResults,
            validateAllProperties: true);

        var errors = validationResults
            .SelectMany(result =>
                (result.MemberNames.Any() ? result.MemberNames : [string.Empty])
                    .Select(member => new
                    {
                        Member = member,
                        Error = result.ErrorMessage ?? "The value is invalid."
                    }))
            .GroupBy(item => item.Member)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.Error).ToArray());

        var title = request switch
        {
            CreateNoteRequest create => create.Title,
            UpdateNoteRequest update => update.Title,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(title))
        {
            errors[nameof(CreateNoteRequest.Title)] =
                ["A title containing non-whitespace characters is required."];
        }

        return errors;
    }
}
