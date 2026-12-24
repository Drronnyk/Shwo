<#
.SYNOPSIS
    Remplit une base de développement avec des données de démonstration, en passant par l'API.

.DESCRIPTION
    Crée trois sites (Akwa et Bonapriso à Douala, Bastos à Yaoundé), deux langues (A1 à B1,
    ouvertes sur les trois sites, avec leur grille de prix), les frais d'inscription du centre, trois
    créneaux, des examens, une secrétaire, un enseignant et 35 apprenants inscrits à des sessions déjà
    commencées, avec des paiements partiels, complets ou en avance : chaque écran (recherche, dossier,
    reçu, impayés) a ainsi quelque chose à montrer, et les listes sont assez longues pour tester la
    recherche et le tri. Des sessions à venir attendent de nouveaux inscrits sur le site Akwa.
    Quatre documents sont en vente, et des images (visages dessinés, emblèmes, couvertures) illustrent les fiches.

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
    ./scripts/donnees-demo.ps1 -Email directeur@shwo.cm -MotDePasse Directeur2026!
    ./scripts/donnees-demo.ps1 -Api https://shwo-test-api.onrender.com/api -Email votre-adresse
#>
param(
    [string] $Api = 'http://localhost:5226/api',
    [string] $Email = 'directeur@shwo.cm',
    [string] $MotDePasse = 'Directeur2026!'
)

$ErrorActionPreference = 'Stop'

# ─── En ligne, jamais les mots de passe de ce fichier : le dépôt est public ──────────────────
$enLigne = -not ([Uri] $Api).IsLoopback
$motDePasseSecretaire = 'Secretaire2026!'
$motDePasseEnseignant = 'Enseignant2026!'
if ($enLigne) {
    # Un identifiant au hasard, plus de quoi satisfaire la règle (majuscule et caractère spécial).
    $motDePasseSecretaire = "S-$([Guid]::NewGuid())"
    $motDePasseEnseignant = "E-$([Guid]::NewGuid())"
    if (-not $PSBoundParameters.ContainsKey('MotDePasse')) {
        # Demandé à l'écran plutôt qu'écrit dans la commande : PowerShell garde l'historique des commandes.
        $saisie = Read-Host "Mot de passe de $Email" -AsSecureString
        $MotDePasse = (New-Object System.Net.NetworkCredential('', $saisie)).Password
    }
}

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

# Le code HTTP de la réponse, ou 0 si l'API n'a pas répondu du tout.
function CodeHttp($Erreur) {
    if ($Erreur.Exception.Response) { [int] $Erreur.Exception.Response.StatusCode } else { 0 }
}

# Arrête le script en disant quoi faire, sans la trace de PowerShell.
function Arreter([string[]] $Lignes) {
    Write-Host $Lignes[0] -ForegroundColor Red
    $Lignes | Select-Object -Skip 1 | ForEach-Object { Write-Host "  $_" }
    exit 1
}

$commandeMigration = 'dotnet ef database update --project src/Shwo.Infrastructure --startup-project src/Shwo.Infrastructure'

# Une connexion ratée a plusieurs causes : le code HTTP les distingue.
function ArreterConnexion($Erreur) {
    $code = CodeHttp $Erreur
    if ($code -eq 0) {
        Arreter @(
            "L'API ne répond pas sur $Api.",
            'La lancer dans un autre terminal, et attendre « Now listening on » :',
            '  dotnet run --project src/Shwo.Api --launch-profile http',
            "Si elle tourne à une autre adresse, l'ajouter à la commande : -Api `"http://localhost:PORT/api`"",
            "Détail : $($Erreur.Exception.Message)")
    }
    if ($code -eq 401) {
        Arreter @(
            "L'API répond, mais refuse le compte $Email : e-mail ou mot de passe incorrect, ou compte bloqué.",
            'Utiliser le compte directeur qui ouvre http://localhost:4200, en ajoutant à la commande :',
            '  -Email "votre-adresse" -MotDePasse "votre-mot-de-passe"',
            'Changer les user-secrets ne change pas un compte déjà créé.',
            'Après 5 essais ratés, le compte est bloqué 15 minutes : attendre avant de recommencer.')
    }
    if ($code -ge 500) {
        Arreter @(
            "L'API répond, mais échoue (erreur $code) : PostgreSQL est peut-être arrêté, ou la base n'est pas à jour.",
            'La cause exacte est écrite en rouge dans le terminal de l''API. Pour mettre la base à jour :',
            "  $commandeMigration")
    }
    Arreter @("Connexion refusée par l'API (erreur $code) : $(MessageApi $Erreur)")
}

# L'envoi d'un fichier (champ « fichier ») : Invoke-RestMethod ne sait pas le faire dans Windows PowerShell 5.1.
Add-Type -AssemblyName System.Net.Http
function EnvoyerPhoto([string] $Chemin, [string] $Image) {
    $client = New-Object System.Net.Http.HttpClient
    $formulaire = New-Object System.Net.Http.MultipartFormDataContent
    try {
        $client.DefaultRequestHeaders.Add('Authorization', $script:entetes.Authorization)
        $octets = [System.IO.File]::ReadAllBytes((Join-Path $PSScriptRoot "images-demo/$Image.webp"))
        $fichier = New-Object System.Net.Http.ByteArrayContent -ArgumentList @(, $octets)
        $fichier.Headers.ContentType = 'image/webp'
        $formulaire.Add($fichier, 'fichier', "$Image.webp")
        $reponse = $client.PutAsync("$Api$Chemin/photo", $formulaire).Result
        if (-not $reponse.IsSuccessStatusCode) {
            Write-Host "  $Image non importée : $($reponse.Content.ReadAsStringAsync().Result)" -ForegroundColor Yellow
        }
    } finally {
        $formulaire.Dispose()
        $client.Dispose()
    }
}

function IlYa([int] $JoursAvant) {
    (Get-Date).AddDays(-$JoursAvant).ToString('yyyy-MM-dd')
}

# ─── Connexion du directeur ──────────────────────────────────────────────────────────────────
$script:entetes = @{}
try {
    $jeton = Appeler POST '/auth/connexion' @{ email = $Email; motDePasse = $MotDePasse }
} catch {
    ArreterConnexion $_
}
$script:entetes = @{ Authorization = "Bearer $($jeton.valeur)" }

# La connexion peut marcher sur une base en retard d'une migration : on le vérifie avant de créer quoi que ce soit.
try {
    $null = Liste '/examens'
} catch {
    if ((CodeHttp $_) -lt 500) { throw }
    Arreter @(
        "Connexion réussie, mais l'API n'arrive pas à lire la base : il manque sans doute une migration.",
        "Arrêter l'API, mettre la base à jour, relancer l'API, puis ce script :",
        "  $commandeMigration")
}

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
$bastos = Site 'Bastos' 'Yaoundé'

$langues = Liste '/langues'
function Langue([string] $Nom, [string] $Code, [string] $Drapeau, [string] $Couleur, [string] $Description) {
    $existante = $langues | Where-Object code -eq $Code
    if ($existante) { return $existante.id }
    Appeler POST '/langues' @{
        nom = $Nom; code = $Code; drapeau = $Drapeau; couleur = $Couleur; description = $Description; fraisInscription = 10000
        niveaux = @(
            @{ niveau = 'A1'; dureeSemaines = 12 },
            @{ niveau = 'A2'; dureeSemaines = 12 },
            @{ niveau = 'B1'; dureeSemaines = 16 }
        )
    }
}
$anglais = Langue 'Anglais' 'en' 'gb' '#1d4ed8' 'Anglais général, du débutant au niveau intermédiaire.'
$allemand = Langue 'Allemand' 'de' 'de' '#b45309' 'Allemand général, avec préparation aux examens du Goethe-Institut.'

# Chaque langue est ouverte sur les trois sites (sans effet si c'est déjà fait), puis sa grille de prix est
# enregistrée d'un coup : le prix du niveau entier, par site. Bonapriso est un peu plus cher.
$grilles = @{
    $anglais = @{ A1 = 75000; A2 = 75000; B1 = 90000 }
    $allemand = @{ A1 = 105000; A2 = 105000; B1 = 120000 }
}
foreach ($langueId in $grilles.Keys) {
    $cases = @()
    foreach ($site in @($akwa, $bonapriso, $bastos)) {
        $null = Appeler PUT "/langues/$langueId/sites/$site" @{}
        foreach ($niveau in $grilles[$langueId].Keys) {
            $prix = $grilles[$langueId][$niveau]
            if ($site -eq $bonapriso) { $prix += 15000 }
            $cases += @{ siteId = $site; niveau = $niveau; prix = $prix }
        }
    }
    $null = Appeler PUT "/langues/$langueId/tarifs" @{ cases = $cases }
}

# Le cours suivi par chaque apprenant : une langue et un niveau. Le prix vient de la grille de son site.
$anglaisA1 = @{ langueId = $anglais; niveau = 'A1' }
$anglaisA2 = @{ langueId = $anglais; niveau = 'A2' }
$anglaisB1 = @{ langueId = $anglais; niveau = 'B1' }
$allemandA1 = @{ langueId = $allemand; niveau = 'A1' }
$allemandA2 = @{ langueId = $allemand; niveau = 'A2' }
$allemandB1 = @{ langueId = $allemand; niveau = 'B1' }

# ─── Comptes du personnel ────────────────────────────────────────────────────────────────────
Write-Host 'Comptes de la secrétaire et de l''enseignant…'
$comptes = @(
    @{ email = 'secretaire@shwo.cm'; motDePasse = $motDePasseSecretaire; role = 'Secretaire'; siteId = $akwa },
    @{ email = 'enseignant@shwo.cm'; motDePasse = $motDePasseEnseignant; role = 'Enseignant'; siteId = $akwa }
)
$comptesCrees = @()
foreach ($compte in $comptes) {
    try {
        $null = Appeler POST '/utilisateurs' $compte
        $comptesCrees += $compte
        Write-Host "  $($compte.email) créé."
    } catch {
        # Le plus souvent, le compte existe déjà : il garde alors son mot de passe d'origine.
        Write-Host "  $($compte.email) non créé : $(MessageApi $_)" -ForegroundColor Yellow
    }
}

# ─── Créneaux, examens et enseignante ────────────────────────────────────────────────────────
Write-Host 'Créneaux, examens et enseignante…'
$creneaux = Liste '/creneaux'
function Creneau([string] $Nom, [string] $Debut, [string] $Fin) {
    $existant = $creneaux | Where-Object nom -eq $Nom
    if ($existant) { return $existant.id }
    (Appeler POST '/creneaux' @{ nom = $Nom; heureDebut = $Debut; heureFin = $Fin }).id
}
$matin = Creneau 'Matin' '08:00' '10:30'
$apresMidi = Creneau 'Après-midi' '14:00' '16:30'
$soir = Creneau 'Soir' '17:30' '20:00'

$examens = Liste '/examens'
function Examen([string] $Nom, [string] $Organisme, [string] $LangueId, [string] $Niveau) {
    $existant = $examens | Where-Object { $_.nom -eq $Nom -and $_.niveau -eq $Niveau }
    if ($existant) { return $existant.id }
    (Appeler POST '/examens' @{ nom = $Nom; organisme = $Organisme; langueId = $LangueId; niveau = $Niveau }).id
}
$goetheA1 = Examen 'Goethe-Zertifikat A1' 'Goethe-Institut' $allemand 'A1'
$goetheB1 = Examen 'Goethe-Zertifikat B1' 'Goethe-Institut' $allemand 'B1'
$null = Examen 'IELTS' 'British Council' $anglais 'B1'

$enseignante = Liste "/langues/$allemand/enseignants" | Where-Object { $_.nom -eq 'Ndi' -and $_.prenom -eq 'Rose' } | Select-Object -First 1
$enseignanteId = if ($enseignante) { $enseignante.membreId } else {
    (Appeler POST '/personnel' @{
        nom = 'Ndi'; prenom = 'Rose'; telephone = '+237677300412'; role = 'Enseignant'; siteId = $akwa; languesEnseignees = @($allemand, $anglais)
        dossier = @{
            piece = @{ type = 'Cni'; numero = '118204455'; expireLe = (Get-Date).AddYears(4).ToString('yyyy-MM-dd') }
            etatCivil = @{ dateNaissance = '1990-07-21'; lieuNaissance = 'Limbé'; sexe = 'Feminin'; nationalite = 'CM'; ville = 'Douala'; quartier = 'Bonamoussadi' }
            contrat = @{ type = 'Vacataire'; debut = (Get-Date).AddMonths(-8).ToString('yyyy-MM-dd') }
            niveauEtudes = 'Master'; anneesExperience = 7; certifications = 'Goethe C1, IELTS 8'
            joursDisponibles = @('Monday', 'Wednesday', 'Saturday')
            paie = @{ mode = 'Horaire'; remuneration = 4000; mobileMoney = '+237677300412' }
            urgence = @{ nom = 'Peter Ndi'; lien = 'frère'; telephone = '+237699300413' }
        }
    }).id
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
       paiements = @() },

    # ── Akwa (Douala) ──
    @{ nom = 'Atangana'; prenom = 'Christelle'; tel = '+237677451209'; site = $akwa; tarif = $anglaisA1; debut = 45
       paiements = @(@{ montant = 35000; mode = 'Especes' }, @{ montant = 25000; mode = 'OrangeMoney'; reference = 'MP261102.0814.C31415' }) },
    @{ nom = 'Kamga'; prenom = 'Hervé'; tel = '+237699318874'; site = $akwa; tarif = $allemandA1; debut = 90
       paiements = @(@{ montant = 50000; mode = 'MtnMobileMoney'; reference = 'MM2609.1187.K42' }) },
    @{ nom = 'Ngo Nlend'; prenom = 'Rosine'; tel = '+237655902316'; site = $akwa; tarif = $anglaisB1; debut = 8
       paiements = @(@{ montant = 40000; mode = 'Especes' }) },
    @{ nom = 'Hamadou'; prenom = 'Ibrahim'; tel = '+237690557781'; site = $akwa; tarif = $allemandA2; debut = 150
       paiements = @(@{ montant = 50000; mode = 'Especes' }, @{ montant = 35000; mode = 'OrangeMoney'; reference = 'MP260815.1702.H27182' },
                     @{ montant = 35000; mode = 'OrangeMoney'; reference = 'MP260916.0931.H27183' }) },
    @{ nom = 'Ndifor'; prenom = 'Clinton'; tel = '+237670884512'; site = $akwa; tarif = $anglaisB1; debut = 30; langue = 'Anglais'
       paiements = @(@{ montant = 70000; mode = 'MtnMobileMoney'; reference = 'MM2611.3052.N19' }) },
    @{ nom = 'Tchinda'; prenom = 'Sandrine'; tel = '+237696214470'; site = $akwa; tarif = $anglaisA2; debut = 62
       paiements = @(@{ montant = 35000; mode = 'Especes' }) },
    @{ nom = 'Moukoko'; prenom = 'Patrick'; tel = '+237677006531'; site = $akwa; tarif = $allemandB1; debut = 5
       paiements = @() },
    @{ nom = 'Djoumessi'; prenom = 'Larissa'; tel = '+237698441027'; site = $akwa; tarif = $allemandA1; debut = 25; email = 'larissa.djoumessi@exemple.cm'
       paiements = @(@{ montant = 15000; mode = 'OrangeMoney'; reference = 'MP261114.1205.D16180' }, @{ montant = 35000; mode = 'OrangeMoney'; reference = 'MP261114.1207.D16181' }) },
    @{ nom = 'Onana'; prenom = 'Franck'; tel = '+237650778193'; site = $akwa; tarif = $anglaisA1; debut = 200
       paiements = @(@{ montant = 60000; mode = 'Especes' }, @{ montant = 75000; mode = 'MtnMobileMoney'; reference = 'MM2607.0448.O73' }) },
    @{ nom = 'Bello'; prenom = 'Aminatou'; tel = '+237691675532'; site = $akwa; tarif = $anglaisA1; debut = 15
       paiements = @(@{ montant = 85000; mode = 'Especes' }) },
    @{ nom = 'Wamba'; prenom = 'Steve'; tel = '+237679230045'; site = $akwa; tarif = $allemandA2; debut = 40
       paiements = @(@{ montant = 50000; mode = 'Especes' }) },
    @{ nom = 'Tabi'; prenom = 'Precious'; tel = '+237682519906'; site = $akwa; tarif = $anglaisB1; debut = 75; langue = 'Anglais'; email = 'precious.tabi@exemple.cm'
       paiements = @(@{ montant = 100000; mode = 'OrangeMoney'; reference = 'MP260925.1630.T14142' }) },
    @{ nom = 'Ekwalla'; prenom = 'Danielle'; tel = '+237694336718'; site = $akwa; tarif = $anglaisA2; debut = 110
       paiements = @(@{ montant = 35000; mode = 'Especes' }) },

    # ── Bonapriso (Douala) ──
    @{ nom = 'Dikongue'; prenom = 'Marc-Aurèle'; tel = '+237677912384'; site = $bonapriso; tarif = $anglaisB1; debut = 50
       paiements = @(@{ montant = 70000; mode = 'MtnMobileMoney'; reference = 'MM2610.2215.D58' }) },
    @{ nom = 'Fokou'; prenom = 'Ornella'; tel = '+237699540261'; site = $bonapriso; tarif = $allemandA1; debut = 130
       paiements = @(@{ montant = 50000; mode = 'Especes' }, @{ montant = 35000; mode = 'Especes' }, @{ montant = 35000; mode = 'OrangeMoney'; reference = 'MP261008.0957.F57721' }) },
    @{ nom = 'Ebelle'; prenom = 'Yannick'; tel = '+237651230987'; site = $bonapriso; tarif = $anglaisA1; debut = 3
       paiements = @(@{ montant = 35000; mode = 'OrangeMoney'; reference = 'MP261206.1110.E66260' }) },
    @{ nom = 'Nguemo'; prenom = 'Carine'; tel = '+237693087745'; site = $bonapriso; tarif = $allemandB1; debut = 95
       paiements = @(@{ montant = 55000; mode = 'Especes' }) },
    @{ nom = 'Achu'; prenom = 'Emmanuel'; tel = '+237674665120'; site = $bonapriso; tarif = $anglaisA2; debut = 20; langue = 'Anglais'
       paiements = @() },
    @{ nom = 'Mbida'; prenom = 'Joséphine'; tel = '+237697123908'; site = $bonapriso; tarif = $anglaisB1; debut = 160
       paiements = @(@{ montant = 40000; mode = 'Especes' }, @{ montant = 30000; mode = 'Especes' }, @{ montant = 30000; mode = 'OrangeMoney'; reference = 'MP260902.1544.M33333' },
                     @{ montant = 30000; mode = 'Especes' }, @{ montant = 30000; mode = 'MtnMobileMoney'; reference = 'MM2611.0905.M61' }) },
    @{ nom = 'Kotto'; prenom = 'Arnaud'; tel = '+237680447213'; site = $bonapriso; tarif = $allemandA2; debut = 28
       paiements = @(@{ montant = 50000; mode = 'MtnMobileMoney'; reference = 'MM2611.1738.K90' }) },

    # ── Bastos (Yaoundé) ──
    @{ nom = 'Owona'; prenom = 'Stéphanie'; tel = '+237677238854'; site = $bastos; tarif = $allemandA1; debut = 65
       paiements = @(@{ montant = 85000; mode = 'OrangeMoney'; reference = 'MP261005.0822.O44444' }) },
    @{ nom = 'Ndzana'; prenom = 'Rodrigue'; tel = '+237699784102'; site = $bastos; tarif = $anglaisB1; debut = 35
       paiements = @(@{ montant = 70000; mode = 'Especes' }) },
    @{ nom = 'Ngwa'; prenom = 'Blessing'; tel = '+237675310648'; site = $bastos; tarif = $anglaisA1; debut = 10; langue = 'Anglais'; email = 'blessing.ngwa@exemple.cm'
       paiements = @(@{ montant = 35000; mode = 'MtnMobileMoney'; reference = 'MM2611.1419.N27' }) },
    @{ nom = 'Oumarou'; prenom = 'Fadimatou'; tel = '+237696902451'; site = $bastos; tarif = $allemandA2; debut = 85
       paiements = @(@{ montant = 50000; mode = 'Especes' }, @{ montant = 35000; mode = 'Especes' }) },
    @{ nom = 'Nyobe'; prenom = 'Thierry'; tel = '+237652664379'; site = $bastos; tarif = $anglaisA2; debut = 2
       paiements = @(@{ montant = 10000; mode = 'Especes' }) },
    @{ nom = 'Fon'; prenom = 'Ernestine'; tel = '+237671553290'; site = $bastos; tarif = $anglaisB1; debut = 120; langue = 'Anglais'
       paiements = @(@{ montant = 160000; mode = 'OrangeMoney'; reference = 'MP260811.1003.F55555' }) },
    @{ nom = 'Mballa'; prenom = 'Cédric'; tel = '+237698006617'; site = $bastos; tarif = $allemandB1; debut = 45
       paiements = @(@{ montant = 55000; mode = 'Especes' }) }
)

# On s'inscrit toujours à une session. Celles du passé se déduisent de la liste ci-dessus : pour un même site et un
# même cours, une session commence avec le premier arrivé et prend les retardataires des 30 jours suivants.
foreach ($groupe in $apprenants | Group-Object { "$($_.site)|$($_.tarif.langueId)|$($_.tarif.niveau)" }) {
    $rentree = $null
    foreach ($a in $groupe.Group | Sort-Object { $_.debut } -Descending) {
        if ($null -eq $rentree -or $rentree.debut - $a.debut -gt 30) { $rentree = @{ debut = $a.debut; id = $null } }
        $a.rentree = $rentree
    }
}

# Le profil de chaque apprenant, varié mais identique à chaque passage : il dépend de son rang dans la liste.
$femmes = @('Aïcha', 'Lydie', 'Mireille', 'Grâce', 'Christelle', 'Rosine', 'Sandrine', 'Larissa', 'Aminatou', 'Precious', 'Danielle',
            'Ornella', 'Carine', 'Joséphine', 'Stéphanie', 'Blessing', 'Fadimatou', 'Ernestine')
$quartiers = @{ $akwa = @('Akwa', 'Makepe', 'Bonamoussadi', 'Deïdo'); $bonapriso = @('Bonapriso', 'Bali', 'New Bell'); $bastos = @('Bastos', 'Essos', 'Mvan') }
function Profil($a, [int]$rang) {
    # Un sur neuf est mineur : il vient avec un acte de naissance et un parent ou tuteur.
    $mineur = $rang % 9 -eq 4
    $age = $(if ($mineur) { 15 } else { 19 + $rang % 17 })
    $profil = @{
        piece = @{ type = @('Cni', 'Cni', 'Passeport', 'Recepisse')[$rang % 4]; numero = [string](100200300 + 7919 * $rang)
                   expireLe = (Get-Date).AddDays(60 * ($rang % 40) - 60).ToString('yyyy-MM-dd') }
        etatCivil = @{
            dateNaissance = (Get-Date).AddYears(-$age).AddDays(-11 * ($rang % 30) - 1).ToString('yyyy-MM-dd')
            lieuNaissance = @('Douala', 'Yaoundé', 'Bafoussam', 'Garoua', 'Bamenda')[$rang % 5]
            sexe = $(if ($femmes -contains $a.prenom) { 'Feminin' } else { 'Masculin' }); nationalite = 'CM'
            ville = $(if ($a.site -eq $bastos) { 'Yaoundé' } else { 'Douala' }); quartier = $quartiers[$a.site][$rang % $quartiers[$a.site].Count]
        }
        niveauEtudes = @('Baccalaureat', 'Licence', 'BacPlus2', 'Probatoire', 'Master')[$rang % 5]
        profession = @('Comptable', 'Fonctionnaire', 'Libraire', 'Journaliste')[$rang % 4]
        objectif = @('Visa', 'Etudes', 'Travail', 'RegroupementFamilial', 'Examen')[$rang % 5]
    }
    if ($mineur) {
        $profil.piece = @{ type = 'ActeNaissance'; numero = "2011/$(1000 + $rang)" }
        $profil.niveauEtudes = 'Bepc'
        $profil.profession = 'Élève'
        $profil.responsable = @{ nom = "Rose $($a.nom)"; filiation = @('Mere', 'Tuteur')[$rang % 2]; telephone = '+2376990{0:00000}' -f (10000 + $rang) }
    }
    $profil
}

Write-Host 'Apprenants, sessions, inscriptions et paiements…'
$crees = 0
$rang = -1
foreach ($a in $apprenants) {
    $rang++
    # Déjà connu (même numéro) : on ne le recrée pas, sinon chaque passage ajouterait des doublons.
    $chiffres = $a.tel.Substring(4)
    $connu = @(Appeler GET "/apprenants?q=$chiffres" | ForEach-Object { $_ }) | Where-Object telephone -eq $a.tel
    if ($connu) {
        Write-Host "  $($a.prenom) $($a.nom) existe déjà, on passe."
        continue
    }
    $enregistre = Appeler POST '/apprenants' @{
        nom = $a.nom; prenom = $a.prenom; telephone = $a.tel; email = $a.email
        langueInterface = $(if ($a.langue) { $a.langue } else { 'Francais' }); siteId = $a.site
        profil = Profil $a $rang
    }
    # Créée au premier inscrit qui en a besoin : relancer le script n'ajoute pas de sessions vides.
    if ($null -eq $a.rentree.id) {
        $a.rentree.id = (Appeler POST '/sessions' @{
            siteId = $a.site; langueId = $a.tarif.langueId; niveau = $a.tarif.niveau
            reglages = @{
                dateDebut = (IlYa $a.rentree.debut); joursRetardAdmis = 30; creneauId = $(if ($a.tarif.langueId -eq $anglais) { $matin } else { $soir })
                jours = @('Monday', 'Wednesday', 'Friday')
            }
        }).id
    }
    # La date d'arrivée passée : le directeur seul peut la donner, pour reprendre l'existant.
    $inscription = Appeler POST '/inscriptions' @{ apprenantId = $enregistre.apprenantId; sessionId = $a.rentree.id; dateArrivee = (IlYa $a.debut) }
    foreach ($p in $a.paiements) {
        $null = Appeler POST "/inscriptions/$inscription/paiements" @{ montant = $p.montant; mode = $p.mode; reference = $p.reference }
    }
    Write-Host "  $($a.prenom) $($a.nom)"
    $crees++
}

# ─── Sessions à venir, sur le site Akwa ───────────────────────────────────────────────────────
# L'allemand A1 du matin et du soir ont les mêmes dates : un inscrit peut passer de l'un à l'autre.
if (-not (Liste "/sessions?siteId=$akwa" | Where-Object etat -eq 'AVenir')) {
    Write-Host 'Sessions à venir…'
    $rentree = IlYa -14
    $aVenir = @(
        @{ langueId = $allemand; niveau = 'A1'; reglages = @{ places = 15; joursRetardAdmis = 7; creneauId = $matin; enseignantId = $enseignanteId; jours = @('Monday', 'Tuesday', 'Thursday') } },
        @{ langueId = $allemand; niveau = 'A1'; reglages = @{ places = 12; joursRetardAdmis = 7; creneauId = $soir; jours = @('Monday', 'Tuesday', 'Thursday') } },
        @{ langueId = $anglais; niveau = 'A2'; reglages = @{ joursRetardAdmis = 7; creneauId = $apresMidi; jours = @('Tuesday', 'Friday') } },
        @{ examenId = $goetheB1; reglages = @{ dateFin = (IlYa -56); places = 10; prix = 45000; creneauId = $soir; enseignantId = $enseignanteId; jours = @('Saturday') } },
        @{ examenId = $goetheA1; reglages = @{ dateFin = (IlYa -42); places = 10 } }
    )
    foreach ($session in $aVenir) {
        $session.siteId = $akwa
        $session.reglages.dateDebut = $rentree
        $null = Appeler POST '/sessions' $session
    }
}

# ─── Documents en vente ──────────────────────────────────────────────────────────────────────
Write-Host 'Documents…'
$documents = Liste '/documents'
function Document([string] $Titre, [string] $LangueId, [string] $Niveau, [int] $Prix, [int] $Stock) {
    if ($documents | Where-Object titre -eq $Titre) { return }
    $document = Appeler POST '/documents' @{ titre = $Titre; langueId = $LangueId; niveau = $(if ($Niveau) { $Niveau } else { $null }); prix = $Prix }
    if ($Stock -gt 0) { $null = Appeler POST "/documents/$($document.id)/stock" @{ siteId = $akwa; quantite = $Stock } }
}
Document 'Cahier d''exercices, allemand A1' $allemand 'A1' 6500 24
Document 'Préparer l''examen, allemand B1' $allemand 'B1' 9000 3
Document 'Cahier d''exercices, anglais A1' $anglais 'A1' 6000 18
Document 'Dictionnaire de poche anglais-français' $anglais '' 7500 0

# ─── Images ──────────────────────────────────────────────────────────────────────────────────
# Des dessins libres de droits (voir docs/photos.md). Une fiche qui a déjà sa photo la garde.
Write-Host 'Images…'
$visages = [ordered]@{
    'aicha-mbarga' = '677123456'; 'lydie-ngo-bassa' = '699000111'; 'junior-essomba' = '655443322'; 'brice-fotso' = '670112233'
    'mireille-tchoupo' = '691223344'; 'paul-abena' = '675009988'; 'christelle-atangana' = '677451209'; 'herve-kamga' = '699318874'
    'clinton-ndifor' = '670884512'; 'sandrine-tchinda' = '696214470'; 'larissa-djoumessi' = '698441027'
}
foreach ($visage in $visages.Keys) {
    # Le prénom aussi doit correspondre : un numéro peut servir à toute une famille.
    $prenom = $visage.Split('-')[0]
    Liste "/apprenants?q=$($visages[$visage])" |
        Where-Object { -not $_.photoModifieeLe -and ($_.prenom -replace 'ï', 'i' -replace 'é', 'e') -eq $prenom } |
        Select-Object -First 1 | ForEach-Object { EnvoyerPhoto "/apprenants/$($_.id)" "visage-$visage" }
}
if (-not (Appeler GET "/personnel/$enseignanteId").photoModifieeLe) { EnvoyerPhoto "/personnel/$enseignanteId" 'visage-rose-ndi' }

$logos = @{ 'Goethe-Zertifikat A1' = 'allemand-a1'; 'Goethe-Zertifikat B1' = 'allemand-b1'; 'IELTS' = 'anglais-b1' }
Liste '/examens' | Where-Object { -not $_.photoModifieeLe -and $logos.ContainsKey($_.nom) } |
    ForEach-Object { EnvoyerPhoto "/examens/$($_.id)" "examen-$($logos[$_.nom])" }

$couvertures = @{
    'Cahier d''exercices, allemand A1' = 'cahier-allemand-a1'; 'Préparer l''examen, allemand B1' = 'preparation-allemand-b1'
    'Cahier d''exercices, anglais A1' = 'cahier-anglais-a1'; 'Dictionnaire de poche anglais-français' = 'dictionnaire-anglais'
}
Liste '/documents' | Where-Object { -not $_.photoModifieeLe -and $couvertures.ContainsKey($_.titre) } |
    ForEach-Object { EnvoyerPhoto "/documents/$($_.id)" "document-$($couvertures[$_.titre])" }

# ─── Résumé ──────────────────────────────────────────────────────────────────────────────────
$impayes = Appeler GET '/impayes'
Write-Host ''
Write-Host "Terminé : $crees apprenants ajoutés. En tout, $($impayes.dossiers.Count) dossiers en retard ($($impayes.montantTotal) FCFA à recouvrer)." -ForegroundColor Green
Write-Host ''
Write-Host "Comptes pour se connecter$(if (-not $enLigne) { ' sur http://localhost:4200' }) :"
Write-Host "  Directeur   $Email (le mot de passe utilisé pour ce script), tous les sites"
if ($enLigne) {
    # Un compte qui existait déjà garde son ancien mot de passe : on n'affiche que ceux créés à l'instant.
    foreach ($compte in $comptesCrees) { Write-Host "  $($compte.role)  $($compte.email) / $($compte.motDePasse), site Akwa" }
    Write-Host 'À noter maintenant : ces mots de passe tirés au sort ne seront plus affichés.' -ForegroundColor Yellow
} else {
    Write-Host "  Secrétaire  secretaire@shwo.cm / $motDePasseSecretaire, site Akwa"
    Write-Host "  Enseignant  enseignant@shwo.cm / $motDePasseEnseignant, site Akwa"
}
