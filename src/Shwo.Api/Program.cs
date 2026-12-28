using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using Shwo.Api.Common;
using Shwo.Application;
using Shwo.Application.Abstractions;
using Shwo.Infrastructure;
using Shwo.Infrastructure.Emails;
using Shwo.Infrastructure.Identite;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Journaux : Serilog remplace le logger par défaut. Niveaux et sorties se règlent dans appsettings (section « Serilog »).
builder.Services.AddSerilog((services, journal) => journal
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Composition root : le seul endroit qui connaît toutes les couches et les assemble.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Shwo") ?? string.Empty);
builder.Services.AddIdentite(builder.Configuration);
builder.Services.AddEmails(builder.Configuration);
builder.Services.AddSingleton<ILiensFront, LiensFront>();
builder.Services.AddSingleton<FileMotsDePasseOublies>();
builder.Services.AddHostedService<TraitementMotsDePasseOublies>();
builder.Services.AddHostedService<VeilleAbonnements>();

// Authentification : chaque requête présente un jeton JWT signé par l'API (voir POST /api/auth/connexion).
OptionsJwt jwt = builder.Configuration.GetSection(OptionsJwt.Section).Get<OptionsJwt>()!;
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // On garde les noms courts du jeton (« sub », « role ») au lieu des longues URI de .NET.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Emetteur,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = GenerateurJeton.CleDeSignature(jwt),
            NameClaimType = "email",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromMinutes(1),
        };

        // Un jeton bien signé ne suffit plus : le compte doit être encore actif, et son tampon de sécurité
        // inchangé depuis la connexion. Sinon (désactivation, nouveau rôle, nouveau mot de passe) : 401.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async contexte =>
            {
                if (contexte.HttpContext.GetEndpoint()?.Metadata.GetMetadata<SansLectureDuCompteAttribute>() is not null)
                {
                    return;
                }

                // Un jeton d'avant les centres n'a pas de « centre_id » : il est refusé, il faut se reconnecter.
                bool valide = Guid.TryParse(contexte.Principal?.FindFirst("sub")?.Value, out Guid id)
                    && Guid.TryParse(contexte.Principal!.FindFirst(GenerateurJeton.RevendicationCentre)?.Value, out _)
                    && contexte.Principal!.FindFirst(GenerateurJeton.RevendicationTampon)?.Value is string tampon
                    && await contexte.HttpContext.RequestServices
                        .GetRequiredService<Shwo.Application.Abstractions.IServiceIdentite>()
                        .JetonEncoreValideAsync(id, tampon, contexte.HttpContext.RequestAborted);

                if (!valide)
                {
                    contexte.Fail("Jeton révoqué : reconnectez-vous.");
                }
            },
        };
    });

// Le périmètre (site) de la personne connectée, lu dans son jeton et transmis aux cas d'usage.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Shwo.Application.Abstractions.IPerimetreUtilisateur, PerimetreHttp>();

// Le centre de langues de la personne connectée, lu dans son jeton : la base ne montre que ses données.
builder.Services.AddScoped<Shwo.Application.Abstractions.ICentreCourant, CentreHttp>();

// Qui agit, pour le journal d'activité.
builder.Services.AddScoped<Shwo.Application.Abstractions.IAuteurCourant, AuteurHttp>();

// Autorisation : qui a le droit de faire quoi (voir Common/Politiques.cs).
builder.Services.AddAuthorizationBuilder().AjouterPolitiquesShwo();

builder.Services
    .AddControllers()
    // Les enums circulent en texte dans le JSON (« OrangeMoney » plutôt que 2), comme en base.
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AjouterLimitesDebit();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GestionnaireErreursDomaine>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    // Déclare le jeton dans la documentation : Scalar affiche alors un champ pour le coller.
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Le jeton renvoyé par POST /api/auth/connexion.",
    };
    document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
    return Task.CompletedTask;
}));

WebApplication app = builder.Build();

// En ligne, l'API met d'abord la base à jour (Base:MigrerAuDemarrage) : le nouveau code ne tourne jamais sur l'ancienne base.
await app.Services.MigrerBaseSiDemandeAsync(app.Configuration);

// Au premier démarrage, crée le directeur décrit dans la configuration (user-secrets en développement).
await app.Services.InitialiserComptesAsync(app.Configuration);

// Une seule ligne de journal par requête (méthode, chemin, code, durée), complétée par qui l'a faite.
// Jamais le corps de la requête : il peut contenir un mot de passe.
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} → {StatusCode} en {Elapsed:0} ms ({Utilisateur}, {Role}, site {Site})";
    // Les appels de santé de l'hébergeur et l'attente des écrans ouverts, toutes les quelques secondes, noieraient les vraies requêtes.
    options.GetLevel = (http, _, erreur) =>
        erreur is not null || http.Response.StatusCode >= 500 ? LogEventLevel.Error
        : http.Request.Path == "/api/sante" || http.Request.Path == "/api/acces/changements" ? LogEventLevel.Debug
        : LogEventLevel.Information;
    options.EnrichDiagnosticContext = (contexte, http) =>
    {
        bool connecte = http.User.Identity?.IsAuthenticated == true;
        contexte.Set("Utilisateur", connecte ? http.User.FindFirst("email")?.Value : "anonyme");
        contexte.Set("Role", connecte ? http.User.FindFirst("role")?.Value : "-");
        contexte.Set("Site", connecte ? http.User.FindFirst("site_id")?.Value ?? "tous" : "-");
    };
});

// Intercepte les exceptions non gérées et répond en ProblemDetails (400, 409 ou 500).
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Description OpenAPI sur /openapi/v1.json, et interface pour tester l'API sur /scalar.
    // La documentation reste accessible sans jeton (sinon impossible d'aller chercher le jeton).
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference(options => options.WithTitle("Shwo API")).AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Un centre bloqué, ou dont l'abonnement est terminé, n'a plus accès à rien, sauf à la connexion (voir Common/AbonnementRequis.cs).
app.UseMiddleware<AbonnementRequis>();

// Seulement là où un contrôleur le demande (voir Common/LimitesDebit.cs).
app.UseRateLimiter();

app.MapControllers();

// L'hébergeur l'appelle toutes les quelques secondes pour savoir si l'API répond. Sans interroger la base :
// sinon elle ne se mettrait jamais en veille, et une panne de base ferait redémarrer l'API pour rien.
app.MapHealthChecks("/api/sante").AllowAnonymous();

await app.RunAsync();

/// <summary>Rend la classe Program visible pour les tests d'intégration (WebApplicationFactory).</summary>
public partial class Program;
