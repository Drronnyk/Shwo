<#
.SYNOPSIS
    Copie toute la base de Shwo dans un fichier, sur ce PC.

.DESCRIPTION
    Neon gratuit ne sait revenir en arrière que de 6 heures : ce fichier est la vraie sauvegarde.
    Il contient tout, photos comprises, et sert aussi à déménager vers un autre hébergeur (restaurer-base.ps1).

    L'adresse de la base est demandée à l'écran : PowerShell garde l'historique des commandes, pas des saisies.
    Docker doit tourner : pg_dump vient de l'image postgres:17, rien d'autre à installer.
    Enregistré en UTF-8 avec BOM pour Windows PowerShell 5.1.

.EXAMPLE
    ./scripts/sauvegarder-base.ps1
#>
param(
    # Hors du dépôt, qui est public : la sauvegarde contient de vraies données.
    [string] $Dossier = (Join-Path $HOME 'Sauvegardes-Shwo')
)

$ErrorActionPreference = 'Stop'

New-Item -ItemType Directory -Force -Path $Dossier | Out-Null
$Dossier = (Resolve-Path $Dossier).Path
$nom = "shwo-$(Get-Date -Format 'yyyy-MM-dd-HHmmss').dump"
$chemin = Join-Path $Dossier $nom

$saisie = Read-Host 'Adresse de la base (postgresql://...)' -AsSecureString
$env:SHWO_BASE = (New-Object System.Net.NetworkCredential('', $saisie)).Password.Trim()
try {
    # « -e SHWO_BASE » sans valeur : Docker la lit dans l'environnement, elle n'apparaît pas dans la commande.
    docker run --rm -e SHWO_BASE -v "${Dossier}:/sauvegardes" postgres:17 `
        sh -c "pg_dump --dbname=`$SHWO_BASE --format=custom --no-owner --no-privileges --file=/sauvegardes/$nom"
    $reussie = $LASTEXITCODE -eq 0
}
finally {
    Remove-Item Env:SHWO_BASE -ErrorAction SilentlyContinue
}

if (-not $reussie) {
    # Un fichier à moitié écrit ferait croire à une sauvegarde.
    Remove-Item $chemin -ErrorAction SilentlyContinue
    Write-Host 'Sauvegarde échouée : rien n''a été gardé. La cause est affichée ci-dessus.' -ForegroundColor Red
    exit 1
}

Write-Host "Sauvegarde terminée : $chemin ($([math]::Round((Get-Item $chemin).Length / 1KB)) Ko)" -ForegroundColor Green
