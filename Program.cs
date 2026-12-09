using NoteTakingApp;
using NoteTakingApp.Endpoints;
using NoteTakingApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton<INoteService, NoteTaking>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () =>
{
    return Results.Ok("Healthy");
});

app.MapNotesEndpoints();
app.MapNotePages();

app.Run();