using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NoteTakingApp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<NoteTaking>();

var app = builder.Build();

app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        Application = "NoteTakingApp",
        Status = "Running"
    });
});

app.MapGet("/health", () =>
{
    return Results.Ok("Healthy");
});

app.MapGet("/notes", () =>
{
    return Results.Ok(new
    {
        Message = "Notes endpoint is working"
    });
});

var notes = new List<string>();

app.MapPost("/notes", (string note) =>
{
    notes.Add(note);
    return Results.Ok();
});

app.MapGet("/notes", () =>
{
    return Results.Ok(notes);
});

app.Run();