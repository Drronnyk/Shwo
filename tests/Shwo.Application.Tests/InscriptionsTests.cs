using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Examens;
using Shwo.Domain.Plateforme;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

public class InscriptionsTests
{
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxSessionDepot _sessions = new();
    private readonly FauxExamenDepot _examens = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // Le 20 mars 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private static readonly Guid Akwa = Guid.NewGuid();

    private readonly FauxLangueDepot _langues = new();

    private readonly Apprenant _aicha = Apprenant.Creer(
        "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Akwa);

    // L'anglais, ouvert à Akwa, en A1 (12 semaines) et B1 (10 semaines), avec 10 000 FCFA de frais. Seul B1 a un prix.
    private readonly Langue _anglais = Langue.Creer("Anglais", "en", fraisInscription: Montant.Creer(10_000m));
    private readonly Tarif _anglaisB1;

    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    // Un cours de B1 qui commence aujourd'hui et finit le 29 mai, sans retardataire ni limite de places.
    private readonly Session _session;

    public InscriptionsTests()
    {
        _anglais.DefinirNiveaux([(Niveau.A1, 12), (Niveau.B1, 10)]);
        _anglais.ActiverSur(Akwa);
        _langues.Ajouter(_anglais);
        _anglaisB1 = Tarif.Creer(_anglais.Id, Akwa, Niveau.B1, Montant.Creer(75_000m));
        _apprenants.Ajouter(_aicha);
        _tarifs.Tarifs.Add(_anglaisB1);
        _session = Session.CreerCours(Akwa, _anglais.Id, Niveau.B1, Le20Mars, new DateOnly(2027, 5, 29));
        _sessions.Ajouter(_session);
    }

    private readonly FauxDocumentDepot _documents = new();

    private InscrireApprenant Inscrire(Guid? siteImpose = null, FauxForfait? forfait = null) =>
        new(_apprenants, _sessions, _examens, _langues, _tarifs, _inscriptions, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose), new FauxSiteDepot(), _documents, forfait?.Limites ?? FauxForfait.SansLimite());

    private Apprenant NouvelApprenant(string prenom)
    {
        Apprenant apprenant = Apprenant.Creer("Ngo", prenom, Telephone.Creer("699000111"), null, LangueInterface.Francais, Akwa);
        _apprenants.Ajouter(apprenant);
        return apprenant;
    }

    private readonly FauxCentreDepot _centres = new();

    private EnregistrerPaiement Payer(Guid? centreId = null) => new(
        _inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, _centres, new FauxCentreCourant(centreId), new FauxReferencePaiementDepot(_inscriptions), NullLogger<EnregistrerPaiement>.Instance);

    private async Task<Inscription> InscriptionDAicha()
    {
        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _session.Id));
        return Assert.Single(_inscriptions.Inscriptions, i => i.Id == resultat.Valeur);
    }

    [Fact]
    public async Task Un_client_devient_apprenant_a_sa_premiere_inscription_une_fois_sa_fiche_completee()
    {
        Apprenant rose = Apprenant.CreerClient("Éto", "Rose", Telephone.Creer("699887766"), Akwa);
        _apprenants.Ajouter(rose);
        InscrireApprenantCommande commande = new(rose.Id, _session.Id);

        Resultat<Guid> incomplete = await Inscrire().ExecuterAsync(commande);
        Assert.Equal("Complétez d'abord la fiche de Rose Éto : la pièce d'identité et la date de naissance.", incomplete.Erreur!.Message);

        rose.Renseigner(Profils.Majeur.VersDomaine(Le20Mars));
        FauxForfait plein = new(new LimitesForfait(1, 5, 1, null, 0)) { Usage = new(1, 0, 0, 0) };
        Assert.Contains("Limite atteinte", (await Inscrire(forfait: plein).ExecuterAsync(commande)).Erreur!.Message);
        Assert.True(rose.EstClient);
        Assert.Empty(_inscriptions.Inscriptions);

        Assert.True((await Inscrire().ExecuterAsync(commande)).EstSucces);
        Assert.False(rose.EstClient);
        // Un apprenant déjà là n'est pas recompté : sa deuxième inscription passe, même au forfait plein.
        Assert.True((await Inscrire(forfait: plein).ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _session.Id))).EstSucces);
    }

    [Fact]
    public async Task L_inscription_prend_les_dates_de_la_session()
    {
        _session.Planifier(new DateOnly(2027, 4, 5), new DateOnly(2027, 6, 14), joursRetardAdmis: 0); // dans deux semaines

        Inscription inscription = await InscriptionDAicha();

        Assert.Equal((_session.Id, Akwa), (inscription.SessionId!.Value, inscription.SiteId));
        Assert.Equal((new DateOnly(2027, 4, 5), new DateOnly(2027, 6, 14)), (inscription.DateDebut, inscription.DateFinNiveau));
        Assert.Equal(Montant.Creer(85_000m), inscription.ResteAPayer);
        Assert.Contains(_session.Id, _sessions.Verrouillees);
    }

    [Fact]
    public async Task Les_livres_compris_du_niveau_sont_promis_a_l_inscrit_sans_changer_ce_qu_il_doit()
    {
        Document headway = Document.Creer("Headway B1", _anglais.Id, Niveau.B1, Montant.Creer(12_000m));
        Document retire = Document.Creer("Ancien manuel", _anglais.Id, Niveau.B1, Montant.Creer(9_000m));
        retire.Retirer();
        _documents.Ajouter(headway);
        _documents.Ajouter(retire);
        _anglais.DefinirNiveaux([(Niveau.B1, 10, null, [headway.Id, retire.Id])]);

        Inscription inscription = await InscriptionDAicha();

        LivreCompris livre = Assert.Single(inscription.LivresCompris); // un livre retiré du catalogue n'est plus promis
        Assert.Equal((headway.Id, "Headway B1", (DateOnly?)null), (livre.DocumentId, livre.Titre, livre.RemisLe));
        Assert.Equal(Montant.Creer(85_000m), inscription.TotalDu);
    }

    [Fact]
    public async Task Un_retardataire_est_admis_dans_le_delai_paie_tout_et_finit_avec_les_autres()
    {
        _session.Planifier(Le20Mars, _session.DateFin, joursRetardAdmis: 7);
        _horloge.Advance(TimeSpan.FromDays(7));

        Inscription inscription = await InscriptionDAicha();

        Assert.Equal((new DateOnly(2027, 3, 27), _session.DateFin), (inscription.DateDebut, inscription.DateFinNiveau));
        Assert.Equal(Montant.Creer(85_000m), inscription.TotalDu);
        // Ses frais sont dus à son arrivée, pas une semaine plus tôt : il n'est pas en retard dès le premier jour.
        Assert.Empty(inscription.Impayes(new DateOnly(2027, 3, 28)));
    }

    [Fact]
    public async Task Apres_le_delai_l_inscription_est_refusee()
    {
        _session.Planifier(Le20Mars, _session.DateFin, joursRetardAdmis: 7);
        _horloge.Advance(TimeSpan.FromDays(8));

        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _session.Id));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("27/03/2027", resultat.Erreur.Message);
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task La_date_du_jour_est_celle_de_Douala_et_non_celle_de_UTC()
    {
        // 23 h 30 le 20 mars à Londres, déjà le 21 à Douala : la session du 20, sans retardataire, n'accepte plus personne.
        _horloge.SetUtcNow(new DateTimeOffset(2027, 3, 20, 23, 30, 0, TimeSpan.Zero));

        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _session.Id));

        Assert.Equal("conflit", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Seul_le_directeur_saisit_une_arrivee_passee()
    {
        _horloge.Advance(TimeSpan.FromDays(30));
        InscrireApprenantCommande commande = new(_aicha.Id, _session.Id, Le20Mars);

        Resultat<Guid> parLaSecretaire = await Inscrire(siteImpose: Akwa).ExecuterAsync(commande);
        Resultat<Guid> parLeDirecteur = await Inscrire().ExecuterAsync(commande);

        Assert.Equal("interdit", parLaSecretaire.Erreur!.Code);
        Assert.Equal(Le20Mars, _inscriptions.Inscriptions.Single(i => i.Id == parLeDirecteur.Valeur).DateDebut);
    }

    [Fact]
    public async Task Une_session_complete_refuse_jusqu_a_ce_qu_un_dossier_se_termine()
    {
        _session.DefinirPlaces(1, placesPrises: 0);
        Inscription premiere = await InscriptionDAicha();
        Apprenant paul = NouvelApprenant("Paul");

        premiere.Suspendre(); // une pause garde la place
        Resultat<Guid> refusee = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(paul.Id, _session.Id));
        premiere.Terminer(Le20Mars);
        Resultat<Guid> acceptee = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(paul.Id, _session.Id));

        Assert.Equal("conflit", refusee.Erreur!.Code);
        Assert.Contains("complète (1 place)", refusee.Erreur.Message);
        Assert.True(acceptee.EstSucces);
    }

    [Fact]
    public async Task On_ne_suit_pas_deux_fois_le_meme_cours_mais_une_preparation_en_plus_oui()
    {
        await InscriptionDAicha();
        Guid memeNiveauLeSoir = _sessions.Cours(Akwa, _anglais.Id, Niveau.B1, Le20Mars);
        Examen ielts = Examen.Creer("IELTS", "British Council", _anglais.Id, Niveau.B1);
        _examens.Ajouter(ielts);
        Session preparation = Session.CreerPreparation(Akwa, ielts, Le20Mars, new DateOnly(2027, 4, 24));
        _sessions.Ajouter(preparation);

        Resultat<Guid> deuxFois = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _session.Id));
        Resultat<Guid> ailleurs = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, memeNiveauLeSoir));
        Resultat<Guid> sansPrix = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, preparation.Id));
        preparation.FixerPrix(Montant.Creer(40_000m));
        Resultat<Guid> preparee = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, preparation.Id));

        Assert.Contains("déjà inscrit", deuxFois.Erreur!.Message);
        Assert.Contains("suit déjà un cours", ailleurs.Erreur!.Message);
        Assert.Contains("pas encore de prix", sansPrix.Erreur!.Message);
        Inscription dossier = _inscriptions.Inscriptions.Single(i => i.Id == preparee.Valeur);
        // Une préparation : son propre prix, sans frais d'inscription, et pas de niveau suivant.
        Assert.Equal(("IELTS", Montant.Creer(40_000m)), (dossier.Examen, dossier.TotalDu));
        dossier.EnregistrerPaiement(Montant.Creer(40_000m), ModePaiement.Especes, null, Le20Mars);
        Assert.False(dossier.EstPretePourLeNiveauSuivant(new DateOnly(2027, 6, 1)));
    }

    [Fact]
    public async Task Inscrire_un_apprenant_inconnu_ou_a_une_session_d_un_autre_site_est_refuse()
    {
        Guid ailleurs = _sessions.Cours(Guid.NewGuid(), _anglais.Id, Niveau.B1, Le20Mars);

        Resultat<Guid> sansApprenant = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(Guid.NewGuid(), _session.Id));
        Resultat<Guid> sansSession = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, Guid.NewGuid()));
        Resultat<Guid> autreSite = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, ailleurs));

        Assert.All([sansApprenant, sansSession, autreSite], r => Assert.Equal("introuvable", r.Erreur!.Code));
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task L_inscription_copie_le_prix_du_site_et_les_frais_de_la_langue()
    {
        Inscription inscription = await InscriptionDAicha();

        Assert.Equal(Montant.Creer(75_000m), inscription.Prix);
        Assert.Equal(Montant.Creer(10_000m), inscription.FraisInscription);
        Assert.Equal(new DateOnly(2027, 5, 29), inscription.DateFinNiveau);
        Assert.Equal(_anglais.Id, inscription.LangueId);
        Assert.Equal(Niveau.B1, inscription.Niveau);
    }

    [Fact]
    public async Task Une_langue_fermee_sur_le_site_de_l_apprenant_est_refusee()
    {
        _anglais.DesactiverSur(Akwa);

        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _session.Id));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("plus ouverte", resultat.Erreur.Message);
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task Un_niveau_sans_prix_sur_le_site_est_refuse()
    {
        Guid enA1 = _sessions.Cours(Akwa, _anglais.Id, Niveau.A1, Le20Mars);

        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, enA1));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("pas encore de prix", resultat.Erreur.Message);
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task Un_paiement_est_date_du_jour_et_renvoie_le_reste_a_payer()
    {
        Inscription inscription = await InscriptionDAicha();

        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 20_000m, ModePaiement.OrangeMoney, "OM-4521"));

        Assert.True(resultat.EstSucces);
        Assert.Equal(65_000m, resultat.Valeur!.ResteAPayer);
        Paiement paiement = Assert.Single(inscription.Paiements);
        Assert.Equal(new DateOnly(2027, 3, 20), paiement.DatePaiement);
    }

    [Fact]
    public async Task Un_moyen_de_paiement_desactive_par_le_centre_est_refuse_au_guichet()
    {
        Inscription inscription = await InscriptionDAicha();
        Centre centre = Centre.Creer("BingDeutsch", _horloge.GetUtcNow());
        centre.ChoisirModesPaiement([ModePaiement.Especes, ModePaiement.VirementBancaire]);
        _centres.Centres.Add(centre);

        Resultat<PaiementEnregistre> orange = await Payer(centre.Id).ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 20_000m, ModePaiement.OrangeMoney, "OM-4521"));
        Assert.Equal("conflit", orange.Erreur!.Code);
        Assert.Empty(inscription.Paiements);

        Resultat<PaiementEnregistre> virement = await Payer(centre.Id).ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 20_000m, ModePaiement.VirementBancaire, " VIR-2027-031 "));
        Assert.True(virement.EstSucces);
        Assert.Equal("VIR-2027-031", Assert.Single(inscription.Paiements).Reference);
    }

    [Fact]
    public async Task Le_prix_du_niveau_se_paie_en_plusieurs_fois_sans_echeancier()
    {
        Inscription inscription = await InscriptionDAicha();
        await Payer().ExecuterAsync(new EnregistrerPaiementCommande(inscription.Id, 35_000m, ModePaiement.Especes, null));
        _horloge.Advance(TimeSpan.FromDays(31));

        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 30_000m, ModePaiement.Especes, null));

        Assert.Equal(20_000m, resultat.Valeur!.ResteAPayer);
        Assert.Empty(inscription.Impayes(new DateOnly(2027, 4, 20)));
    }

    [Fact]
    public async Task Payer_une_inscription_inconnue_est_refuse()
    {
        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(Guid.NewGuid(), 1_000m, ModePaiement.Especes, null));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
