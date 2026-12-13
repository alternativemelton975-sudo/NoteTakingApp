using NoteTakingApp;
using NoteTakingApp.Endpoints;
using NoteTakingApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton<INoteService, NoteTaking>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler();
}

app.UseStatusCodePages();

app.MapGet("/health", () =>
{
    return Results.Ok("Healthy");
});

app.MapNotesEndpoints();
app.MapNotePages();

app.Run();