<#
.SYNOPSIS
    Remet une sauvegarde de Shwo dans une base vide.

.DESCRIPTION
    Sert à vérifier une sauvegarde, à réparer, ou à déménager vers un autre hébergeur.
    Refuse une base qui contient déjà des tables : ce script n'écrase jamais rien.
    Docker doit tourner. Enregistré en UTF-8 avec BOM pour Windows PowerShell 5.1.

.EXAMPLE
    ./scripts/restaurer-base.ps1 -Fichier "$HOME/Sauvegardes-Shwo/shwo-2027-01-02-180000.dump"
#>
param(
    [Parameter(Mandatory)] [string] $Fichier
)

$ErrorActionPreference = 'Stop'

$sauvegarde = Get-Item $Fichier

$saisie = Read-Host 'Adresse de la base VIDE (postgresql://...)' -AsSecureString
$env:SHWO_BASE = (New-Object System.Net.NetworkCredential('', $saisie)).Password.Trim()
try {
    $tables = docker run --rm -e SHWO_BASE postgres:17 sh -c "psql --dbname=`$SHWO_BASE --no-psqlrc -At -c '\dt'"
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'Base injoignable : rien n''a été changé. La cause est affichée ci-dessus.' -ForegroundColor Red
        exit 1
    }
    if ($tables) {
        Write-Host 'Cette base contient déjà des tables : rien n''a été changé. Il faut une base vide.' -ForegroundColor Red
        exit 1
    }

    # Une seule transaction : tout est remis, ou rien.
    docker run --rm -e SHWO_BASE -v "$($sauvegarde.DirectoryName):/sauvegardes:ro" postgres:17 `
        sh -c "pg_restore --dbname=`$SHWO_BASE --no-owner --no-privileges --single-transaction --exit-on-error /sauvegardes/$($sauvegarde.Name)"
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'Restauration échouée : la base est restée vide. La cause est affichée ci-dessus.' -ForegroundColor Red
        exit 1
    }
}
finally {
    Remove-Item Env:SHWO_BASE -ErrorAction SilentlyContinue
}

Write-Host 'Restauration terminée.' -ForegroundColor Green
