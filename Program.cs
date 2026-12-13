using NoteTakingApp;
using NoteTakingApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton<INoteService, NoteTaking>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/health", () => Results.Ok("Healthy"));

app.MapNotePages();

app.Run();