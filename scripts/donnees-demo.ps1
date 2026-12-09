<#
.SYNOPSIS
    Remplit une base de développement avec des données de démonstration, en passant par l'API.

.DESCRIPTION
    Crée deux sites, deux langues, quatre tarifs, une secrétaire, un enseignant et huit apprenants
    inscrits à des dates passées, avec des paiements partiels : chaque écran (recherche, dossier,
    reçu, impayés) a ainsi quelque chose à montrer.

    Le script appelle l'API comme le ferait le front : les règles métier s'appliquent, et rien de ce
    fichier n'existe en production. Les dates sont calculées à partir d'aujourd'hui, donc les retards
    restent réalistes quel que soit le jour où on le lance.

    L'API doit tourner (dotnet run --project src/Shwo.Api --launch-profile http).
    On peut le relancer sans risque, même sur une base où l'on a déjà saisi des données à la main :
    il réutilise les sites, langues et tarifs existants, garde les comptes déjà créés et saute les
    apprenants dont le numéro de téléphone est déjà connu.

    Ce fichier est enregistré en UTF-8 avec BOM : sans cette marque, Windows PowerShell 5.1
    le lirait en ANSI et écrirait « AÃ¯cha » dans la base.

.EXAMPLE
    ./scripts/donnees-demo.ps1
    ./scripts/donnees-demo.ps1 -Email directeur@shwo.cm -MotDePasse Directeur2026
#>
param(
    [string] $Api = 'http://localhost:5226/api',
    [string] $Email = 'directeur@shwo.cm',
    [string] $MotDePasse = 'Directeur2026'
)

$ErrorActionPreference = 'Stop'

function Appeler([string] $Methode, [string] $Chemin, $Corps = $null) {
    $parametres = @{ Method = $Methode; Uri = "$Api$Chemin"; Headers = $script:entetes; ContentType = 'application/json; charset=utf-8' }
    if ($null -ne $Corps) {
        # Encodé en UTF-8 explicitement : Windows PowerShell 5.1 abîmerait sinon « Aïcha » ou « Grâce ».
        $parametres.Body = [System.Text.Encoding]::UTF8.GetBytes(($Corps | ConvertTo-Json -Depth 5))
    }
    Invoke-RestMethod @parametres
}

# Invoke-RestMethod rend un tableau JSON comme un seul objet : on le déroule pour pouvoir le filtrer.
function Liste([string] $Chemin) {
    @(Appeler GET $Chemin | ForEach-Object { $_ })
}

# Le message d'erreur de l'API (ProblemDetails), lisible, à la place de la trace de PowerShell.
function MessageApi($Erreur) {
    try { $probleme = $Erreur.ErrorDetails.Message | ConvertFrom-Json; if ($probleme.detail) { return $probleme.detail }; return $probleme.title }
    catch { return $Erreur.Exception.Message }
}

function IlYa([int] $JoursAvant) {
    (Get-Date).AddDays(-$JoursAvant).ToString('yyyy-MM-dd')
}

# ─── Connexion du directeur ──────────────────────────────────────────────────────────────────
$script:entetes = @{}
try {
    $jeton = Appeler POST '/auth/connexion' @{ email = $Email; motDePasse = $MotDePasse }
} catch {
    Write-Error "Connexion impossible avec $Email. L'API tourne-t-elle sur $Api, et ce compte est-il celui des user-secrets (PremierDirecteur) ?"
}
$script:entetes = @{ Authorization = "Bearer $($jeton.valeur)" }

# ─── Référentiel : on réutilise ce qui existe déjà ───────────────────────────────────────────
Write-Host 'Sites, langues et tarifs…'
$sites = Liste '/sites'
function Site([string] $Nom, [string] $Ville) {
    $existant = $sites | Where-Object nom -eq $Nom
    if ($existant) { return $existant.id }
    Appeler POST '/sites' @{ nom = $Nom; ville = $Ville }
}
$akwa = Site 'Akwa' 'Douala'
$bonapriso = Site 'Bonapriso' 'Douala'

$langues = Liste '/langues'
function Langue([string] $Nom, [string] $Code) {
    $existante = $langues | Where-Object code -eq $Code
    if ($existante) { return $existante.id }
    Appeler POST '/langues' @{ nom = $Nom; code = $Code }
}
$anglais = Langue 'Anglais' 'en'
$allemand = Langue 'Allemand' 'de'

$tarifs = Liste '/tarifs'
function Tarif([string] $LangueId, [string] $Niveau, [int] $Mensualite, [int] $Frais) {
    $existant = $tarifs | Where-Object { $_.langueId -eq $LangueId -and $_.niveau -eq $Niveau }
    if ($existant) { return $existant.id }
    Appeler POST '/tarifs' @{ langueId = $LangueId; niveau = $Niveau; mensualite = $Mensualite; fraisInscription = $Frais }
}
$anglaisA1 = Tarif $anglais 'A1' 25000 10000
$anglaisB1 = Tarif $anglais 'B1' 30000 10000
$allemandA1 = Tarif $allemand 'A1' 35000 15000
$allemandA2 = Tarif $allemand 'A2' 35000 15000

# ─── Comptes du personnel ────────────────────────────────────────────────────────────────────
Write-Host 'Comptes de la secrétaire et de l''enseignant…'
$comptes = @(
    @{ email = 'secretaire@shwo.cm'; motDePasse = 'Secretaire2026'; role = 'Secretaire'; siteId = $akwa },
    @{ email = 'enseignant@shwo.cm'; motDePasse = 'Enseignant2026'; role = 'Enseignant'; siteId = $akwa }
)
foreach ($compte in $comptes) {
    try {
        $null = Appeler POST '/utilisateurs' $compte
        Write-Host "  $($compte.email) créé."
    } catch {
        # Le plus souvent, le compte existe déjà : il garde alors son mot de passe d'origine.
        Write-Host "  $($compte.email) non créé : $(MessageApi $_)" -ForegroundColor Yellow
    }
}

# ─── Apprenants, inscriptions et paiements ───────────────────────────────────────────────────
# Chaque ligne : qui, où, quel cours, il y a combien de jours, et les paiements déjà faits.
$apprenants = @(
    @{ nom = 'Mbarga'; prenom = 'Aïcha'; tel = '+237677123456'; site = $akwa; tarif = $anglaisB1; debut = 100
       paiements = @(@{ montant = 40000; mode = 'OrangeMoney'; reference = 'MP260901.1022.A11111' }) },
    @{ nom = 'Ngo Bassa'; prenom = 'Lydie'; tel = '+237699000111'; site = $akwa; tarif = $allemandA1; debut = 55
       paiements = @(@{ montant = 50000; mode = 'Especes' }) },
    @{ nom = 'Essomba'; prenom = 'Junior'; tel = '+237655443322'; site = $akwa; tarif = $anglaisA1; debut = 20
       paiements = @(@{ montant = 10000; mode = 'Especes' }) },
    @{ nom = 'Fotso'; prenom = 'Brice'; tel = '+237670112233'; site = $akwa; tarif = $allemandA2; debut = 38
       paiements = @(@{ montant = 50000; mode = 'MtnMobileMoney'; reference = 'MM2611.4471.C88' }, @{ montant = 20000; mode = 'Especes' }) },
    @{ nom = 'Tchoupo'; prenom = 'Mireille'; tel = '+237691223344'; site = $akwa; tarif = $anglaisA1; debut = 12
       paiements = @(@{ montant = 35000; mode = 'Especes' }) },
    @{ nom = 'Abena'; prenom = 'Paul'; tel = '+237675009988'; site = $akwa; tarif = $anglaisB1; debut = 70
       paiements = @(@{ montant = 130000; mode = 'Especes' }) },
    @{ nom = "Eto'o"; prenom = 'Samuel'; tel = '+237677889900'; site = $bonapriso; tarif = $anglaisB1; debut = 120
       paiements = @(@{ montant = 40000; mode = 'Especes' }, @{ montant = 30000; mode = 'OrangeMoney'; reference = 'MP261010.0915.B22222' }) },
    @{ nom = 'Nkoulou'; prenom = 'Grâce'; tel = '+237698765432'; site = $bonapriso; tarif = $allemandA1; debut = 34
       paiements = @() }
)

Write-Host 'Apprenants, inscriptions et paiements…'
$crees = 0
foreach ($a in $apprenants) {
    # Déjà connu (même numéro) : on ne le recrée pas, sinon chaque passage ajouterait des doublons.
    $chiffres = $a.tel.Substring(4)
    $connu = @(Appeler GET "/apprenants?q=$chiffres" | ForEach-Object { $_ }) | Where-Object telephone -eq $a.tel
    if ($connu) {
        Write-Host "  $($a.prenom) $($a.nom) existe déjà, on passe."
        continue
    }
    $enregistre = Appeler POST '/apprenants' @{
        nom = $a.nom; prenom = $a.prenom; telephone = $a.tel; email = $null; langueInterface = 'Francais'; siteId = $a.site
    }
    $inscription = Appeler POST '/inscriptions' @{ apprenantId = $enregistre.apprenantId; tarifId = $a.tarif; dateDebut = (IlYa $a.debut) }
    foreach ($p in $a.paiements) {
        $null = Appeler POST "/inscriptions/$inscription/paiements" @{ montant = $p.montant; mode = $p.mode; reference = $p.reference }
    }
    Write-Host "  $($a.prenom) $($a.nom)"
    $crees++
}

# ─── Résumé ──────────────────────────────────────────────────────────────────────────────────
$impayes = Appeler GET '/impayes'
Write-Host ''
Write-Host "Terminé : $crees apprenants ajoutés. En tout, $($impayes.dossiers.Count) dossiers en retard ($($impayes.montantTotal) FCFA à recouvrer)." -ForegroundColor Green
Write-Host ''
Write-Host 'Comptes pour se connecter sur http://localhost:4200 :'
Write-Host "  Directeur   $Email (votre mot de passe des user-secrets), tous les sites"
Write-Host '  Secrétaire  secretaire@shwo.cm / Secretaire2026, site Akwa'
Write-Host '  Enseignant  enseignant@shwo.cm / Enseignant2026, site Akwa'
