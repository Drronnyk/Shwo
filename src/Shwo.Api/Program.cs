using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using Shwo.Api.Common;
using Shwo.Application;
using Shwo.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Composition root : le seul endroit qui connaît toutes les couches et les assemble.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Shwo") ?? string.Empty);

builder.Services
    .AddControllers()
    // Les enums circulent en texte dans le JSON (« OrangeMoney » plutôt que 2), comme en base.
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GestionnaireErreursDomaine>();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

// Intercepte les exceptions non gérées et répond en ProblemDetails (400, 409 ou 500).
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Description OpenAPI sur /openapi/v1.json, et interface pour tester l'API sur /scalar.
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("Shwo API"));
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
