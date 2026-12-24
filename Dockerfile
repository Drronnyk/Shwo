# L'image Docker de l'API : tout ce qu'il faut pour la faire tourner sur n'importe quel serveur Linux.
# Render la construit à chaque mise en ligne. Explications : docs/mettre-en-ligne.md.

# ─── Étape 1 : compiler, avec le SDK .NET complet (lourd, il ne part pas en ligne) ───────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS construction
WORKDIR /depot

# Les fichiers de projet d'abord : tant qu'ils ne changent pas, Docker garde les paquets NuGet déjà téléchargés.
COPY global.json Directory.Build.props ./
COPY src/Shwo.Domain/Shwo.Domain.csproj src/Shwo.Domain/
COPY src/Shwo.Application/Shwo.Application.csproj src/Shwo.Application/
COPY src/Shwo.Infrastructure/Shwo.Infrastructure.csproj src/Shwo.Infrastructure/
COPY src/Shwo.Api/Shwo.Api.csproj src/Shwo.Api/
RUN dotnet restore src/Shwo.Api

COPY src/ src/
RUN dotnet publish src/Shwo.Api --no-restore -c Release -o /publication

# ─── Étape 2 : l'image mise en ligne, avec le strict nécessaire pour exécuter ─────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=construction /publication .

# Le port attendu par Render. Un autre hébergeur peut le changer avec cette même variable.
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

# Un compte sans privilèges, fourni par l'image : une faille dans l'API ne donnerait pas les droits root.
USER $APP_UID
ENTRYPOINT ["dotnet", "Shwo.Api.dll"]
