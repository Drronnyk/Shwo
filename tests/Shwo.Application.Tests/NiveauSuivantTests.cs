using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// « Débuter le niveau suivant » : un niveau fini et soldé ouvre le niveau d'après, dans une session,
/// et l'ancien dossier se termine à la fin de son niveau.
/// </summary>
public class NiveauSuivantTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxSessionDepot _sessions = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // Le 1er juillet 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 7, 1, 9, 0, 0, TimeSpan.Zero));

    private readonly Apprenant _aicha = Apprenant.Creer(
        "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Akwa);

    // L'anglais à Akwa : B1 (12 semaines, 75 000) puis B2 (10 semaines, 90 000), 10 000 de frais.
    private readonly Langue _anglais = Langue.Creer("Anglais", "en", fraisInscription: Montant.Creer(10_000m));

    // La prochaine session de B2 : du 5 juillet au 13 septembre 2027.
    private readonly Guid _sessionB2;

    public NiveauSuivantTests()
    {
        _anglais.DefinirNiveaux([(Niveau.B1, 12), (Niveau.B2, 10)]);
        _anglais.ActiverSur(Akwa);
        _langues.Ajouter(_anglais);
        _tarifs.Tarifs.Add(Tarif.Creer(_anglais.Id, Akwa, Niveau.B1, Montant.Creer(75_000m)));
        _tarifs.Tarifs.Add(Tarif.Creer(_anglais.Id, Akwa, Niveau.B2, Montant.Creer(90_000m)));
        _apprenants.Ajouter(_aicha);
        _sessionB2 = _sessions.Cours(Akwa, _anglais.Id, Niveau.B2, new DateOnly(2027, 7, 5), semaines: 10);
    }

    private PasserAuNiveauSuivant CasDUsage(Guid? siteImpose = null)
    {
        FauxPerimetre perimetre = new(siteImpose);
        InscrireApprenant inscrire = new(_apprenants, _sessions, new FauxExamenDepot(), _langues, _tarifs, _inscriptions, _uniteDeTravail, _horloge, perimetre, new FauxSiteDepot(), new FauxDocumentDepot(), FauxForfait.SansLimite());
        return new PasserAuNiveauSuivant(_apprenants, _inscriptions, inscrire, _uniteDeTravail, _horloge, perimetre);
    }

    /// <summary>B1 de 12 semaines, par défaut du 20 mars au 12 juin 2027.</summary>
    private Inscription B1DAicha(decimal paye = 85_000m, DateOnly? debut = null)
    {
        Tarif tarif = _tarifs.Tarifs[0];
        Inscription b1 = Inscription.Creer(_aicha.Id, Akwa, tarif, Montant.Creer(10_000m), debut ?? new DateOnly(2027, 3, 20), 12);
        if (paye > 0)
        {
            b1.EnregistrerPaiement(Montant.Creer(paye), ModePaiement.Especes, null, new DateOnly(2027, 3, 20));
        }

        _inscriptions.Ajouter(b1);
        return b1;
    }

    [Fact]
    public async Task Un_niveau_fini_et_solde_ouvre_le_suivant_dans_sa_session_et_termine_l_ancien()
    {
        Inscription b1 = B1DAicha();

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Inscription b2 = Assert.Single(_inscriptions.Inscriptions, i => i.Id == resultat.Valeur);
        Assert.Equal((Niveau.B2, _anglais.Id, Akwa, _aicha.Id), (b2.Niveau, b2.LangueId, b2.SiteId, b2.ApprenantId));
        Assert.Equal(_sessionB2, b2.SessionId);
        Assert.Equal((new DateOnly(2027, 7, 5), new DateOnly(2027, 9, 13)), (b2.DateDebut, b2.DateFinNiveau));
        // Les frais d'inscription ne se paient qu'une fois : le niveau suivant ne coûte que son prix.
        Assert.Equal(Montant.Creer(90_000m), b2.TotalDu);
        Assert.Equal(StatutInscription.Terminee, b1.Statut);
        Assert.Equal(new DateOnly(2027, 6, 12), b1.DateFin);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_dossier_deja_termine_continue_sans_repayer_les_frais_et_avec_son_avance()
    {
        Inscription b1 = B1DAicha(paye: 90_000m);
        b1.Terminer(new DateOnly(2027, 6, 20));

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Inscription b2 = Assert.Single(_inscriptions.Inscriptions, i => i.Id == resultat.Valeur);
        Assert.Equal((Montant.Creer(90_000m), Montant.Creer(85_000m)), (b2.TotalDu, b2.ResteAPayer));
        Assert.Equal(new DateOnly(2027, 6, 20), b1.DateFin);
    }

    [Fact]
    public async Task Un_niveau_arrete_en_route_ne_passe_pas_au_suivant()
    {
        Inscription b1 = B1DAicha();
        b1.Terminer(new DateOnly(2027, 5, 1));

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("jusqu'au bout", resultat.Erreur.Message);
    }

    [Fact]
    public async Task On_ne_passe_qu_une_fois_au_niveau_suivant()
    {
        Inscription b1 = B1DAicha();
        await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Assert.Equal("conflit", (await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2))).Erreur!.Code);
        InscriptionDto fiche = (await new ObtenirInscription(_inscriptions, _horloge, FauxPerimetre.Tous).ExecuterAsync(b1.Id)).Valeur!;
        Assert.False(fiche.PretePourNiveauSuivant);
    }

    [Fact]
    public async Task Annuler_le_nouveau_niveau_rend_l_avance_et_repropose_la_suite()
    {
        Inscription b1 = B1DAicha(paye: 90_000m);
        Guid b2 = (await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2))).Valeur;

        await new AnnulerInscription(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, NullLogger<AnnulerInscription>.Instance)
            .ExecuterAsync(new AnnulerInscriptionCommande(b2, "Mauvaise session"));

        InscriptionDto fiche = (await new ObtenirInscription(_inscriptions, _horloge, FauxPerimetre.Tous).ExecuterAsync(b1.Id)).Valeur!;
        Assert.Equal((5_000m, 0m, true), (fiche.Avance, fiche.AvanceReportee, fiche.PretePourNiveauSuivant));
    }

    [Fact]
    public async Task La_session_choisie_doit_etre_un_cours_du_niveau_suivant()
    {
        Inscription b1 = B1DAicha();
        Guid encoreB1 = _sessions.Cours(Akwa, _anglais.Id, Niveau.B1, new DateOnly(2027, 7, 5));

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, encoreB1));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("B2", resultat.Erreur.Message);
        Assert.Equal(StatutInscription.Active, b1.Statut);
        Assert.Equal(1, _uniteDeTravail.TransactionsAnnulees);
    }

    [Fact]
    public async Task Un_niveau_pas_encore_solde_ne_passe_pas_au_suivant()
    {
        Inscription b1 = B1DAicha(paye: 80_000m);

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("5 000", resultat.Erreur.Message);
        Assert.Equal(StatutInscription.Active, b1.Statut);
        Assert.Single(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task Un_niveau_pas_encore_fini_ne_passe_pas_au_suivant()
    {
        // Commencé le 1er mai : le B1 finit le 24 juillet, après aujourd'hui (1er juillet).
        Inscription b1 = B1DAicha(debut: new DateOnly(2027, 5, 1));

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("24/07/2027", resultat.Erreur.Message);
    }

    [Fact]
    public async Task Sans_prix_pour_le_niveau_suivant_le_passage_est_refuse_sans_rien_terminer()
    {
        _tarifs.Tarifs.RemoveAt(1);
        Inscription b1 = B1DAicha();

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Equal(StatutInscription.Active, b1.Statut);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_secretaire_d_un_autre_site_ne_trouve_pas_l_inscription()
    {
        Inscription b1 = B1DAicha();

        Resultat<Guid> resultat = await CasDUsage(siteImpose: Bastos).ExecuterAsync(new PasserAuNiveauSuivantCommande(b1.Id, _sessionB2));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
