using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Sessions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Calendrier;
using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>Ouvrir et régler une session : ce que chacun a le droit de faire, et ce que voient les inscrits.</summary>
public class SessionsTests
{
    private static readonly DateOnly Le6Janvier = new(2027, 1, 6);

    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxExamenDepot _examens = new();
    private readonly FauxCreneauDepot _creneaux = new();
    private readonly FauxJourFermeDepot _joursFermes = new();
    private readonly FauxMembrePersonnelDepot _personnel = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxSessionDepot _sessions = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // Le 15 décembre 2026 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Langue _allemand = Langue.Creer("Allemand", "de", fraisInscription: Montant.Creer(10_000m));
    private readonly Examen _goethe;
    private readonly Creneau _matin = Creneau.Creer("Matin", new TimeOnly(8, 0), new TimeOnly(10, 30));

    public SessionsTests()
    {
        _allemand.DefinirNiveaux([(Niveau.A1, 6), (Niveau.B1, 12)]);
        _allemand.ActiverSur(_akwa.Id);
        _goethe = Examen.Creer("Goethe-Zertifikat B1", "Goethe-Institut", _allemand.Id, Niveau.B1);
        _sites.Sites.AddRange([_akwa, _bastos]);
        _langues.Ajouter(_allemand);
        _examens.Ajouter(_goethe);
        _creneaux.Ajouter(_matin);
        _tarifs.Ajouter(Tarif.Creer(_allemand.Id, _akwa.Id, Niveau.A1, Montant.Creer(105_000m)));
    }

    private FauxPerimetre Secretaire => new(_akwa.Id);

    private DescriptionSessions Description() => new(_examens, _creneaux, _personnel, _tarifs, _inscriptions, _joursFermes, _horloge);

    private CreerSession Creer(FauxPerimetre? qui = null) => new(
        _sessions, _examens, _langues, _sites, new ReglageSession(_personnel, _creneaux, qui ?? FauxPerimetre.Tous), Description(),
        _uniteDeTravail, qui ?? FauxPerimetre.Tous);

    private ModifierSession Modifier(FauxPerimetre? qui = null) => new(
        _sessions, _inscriptions, new ReglageSession(_personnel, _creneaux, qui ?? FauxPerimetre.Tous), Description(),
        _uniteDeTravail, qui ?? FauxPerimetre.Tous);

    private CreerSessionCommande CoursA1(ReglagesSession? reglages = null, Site? site = null) =>
        new((site ?? _akwa).Id, null, _allemand.Id, Niveau.A1, reglages ?? new ReglagesSession(Le6Janvier));

    private CreerSessionCommande Preparation(ReglagesSession reglages) => new(_akwa.Id, _goethe.Id, null, null, reglages);

    [Fact]
    public async Task Une_session_montre_ses_jours_fermes_sans_que_sa_fin_bouge()
    {
        _joursFermes.Ajouter(JourFerme.Creer("Fête de la jeunesse", new(2027, 2, 11), new(2027, 2, 11)));
        _joursFermes.Ajouter(JourFerme.Creer("Assomption", new(2027, 8, 15), new(2027, 8, 15)));

        SessionDto session = (await Creer().ExecuterAsync(CoursA1())).Valeur!;

        Assert.Equal("Fête de la jeunesse", Assert.Single(session.JoursFermes).Nom);
        Assert.Equal(Le6Janvier.AddDays(42), session.DateFin);
    }

    private MembrePersonnel Enseignant(Guid langueId)
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Fotso", "Brice", Telephone.Creer("677000111"), null, RolePersonnel.Enseignant, _akwa.Id, [langueId], _horloge.GetUtcNow());
        _personnel.Ajouter(membre);
        return membre;
    }

    private Inscription Inscrire(Guid sessionId, string prenom = "Aïcha")
    {
        Apprenant apprenant = Apprenant.Creer("Mbarga", prenom, Telephone.Creer("677123456"), null, LangueInterface.Francais, _akwa.Id);
        _apprenants.Ajouter(apprenant);
        Session session = _sessions.Sessions.Single(s => s.Id == sessionId);
        Inscription inscription = Inscription.CreerPourCours(
            apprenant.Id, session, _tarifs.Tarifs[0], Montant.Creer(10_000m), _horloge.AujourdHui());
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    [Fact]
    public async Task Un_cours_finit_d_apres_la_duree_du_niveau_et_montre_le_prix_de_la_grille()
    {
        MembrePersonnel brice = Enseignant(_allemand.Id);

        Resultat<SessionDto> resultat = await Creer().ExecuterAsync(CoursA1(new ReglagesSession(
            Le6Janvier, Places: 15, JoursRetardAdmis: 5, EnseignantId: brice.Id, CreneauId: _matin.Id,
            Jours: [DayOfWeek.Wednesday, DayOfWeek.Monday])));

        SessionDto session = resultat.Valeur!;
        Assert.Equal((new DateOnly(2027, 2, 17), new DateOnly(2027, 1, 11)), (session.DateFin, session.DernierJourInscription));
        Assert.Equal((15, 0, 105_000m, EtatSession.AVenir), (session.Places, session.PlacesPrises, session.Prix, session.Etat));
        Assert.Equal(("Brice Fotso", "Matin"), (session.Enseignant, session.Creneau!.Nom));
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday], session.Jours);
        Assert.Null(session.Refus);
    }

    [Fact]
    public async Task La_secretaire_ouvre_une_session_dans_son_site_seulement()
    {
        Resultat<SessionDto> chezElle = await Creer(Secretaire).ExecuterAsync(CoursA1());
        Resultat<SessionDto> ailleurs = await Creer(Secretaire).ExecuterAsync(CoursA1(site: _bastos));

        Assert.Equal(0, chezElle.Valeur!.JoursRetardAdmis);
        Assert.Equal("introuvable", ailleurs.Erreur!.Code);
    }

    [Fact]
    public async Task Le_delai_des_retardataires_et_le_prix_d_une_preparation_sont_au_directeur()
    {
        DateOnly fin = Le6Janvier.AddDays(42);

        Resultat<SessionDto> delai = await Creer(Secretaire).ExecuterAsync(CoursA1(new ReglagesSession(Le6Janvier, JoursRetardAdmis: 5)));
        Resultat<SessionDto> prix = await Creer(Secretaire).ExecuterAsync(Preparation(new ReglagesSession(Le6Janvier, fin, Prix: 40_000m)));
        Resultat<SessionDto> sansPrix = await Creer(Secretaire).ExecuterAsync(Preparation(new ReglagesSession(Le6Janvier, fin)));

        Assert.Equal("interdit", delai.Erreur!.Code);
        Assert.Equal("interdit", prix.Erreur!.Code);
        Assert.Contains("pas encore de prix", sansPrix.Valeur!.Refus);

        // Le directeur fixe les deux ; la secrétaire peut ensuite changer le reste sans y toucher.
        Guid id = sansPrix.Valeur.Id;
        await Modifier().ExecuterAsync(id, new ReglagesSession(Le6Janvier, fin, JoursRetardAdmis: 5, Prix: 40_000m));
        Resultat<SessionDto> parLaSecretaire = await Modifier(Secretaire).ExecuterAsync(id, new ReglagesSession(Le6Janvier, fin, Places: 10));

        Assert.Equal((10, 5, 40_000m), (parLaSecretaire.Valeur!.Places, parLaSecretaire.Valeur.JoursRetardAdmis, parLaSecretaire.Valeur.Prix));
        Assert.Equal(("Goethe-Zertifikat B1", null), (parLaSecretaire.Valeur.Examen, parLaSecretaire.Valeur.Refus));
    }

    [Fact]
    public async Task L_enseignant_doit_enseigner_la_langue_au_niveau_de_la_session()
    {
        MembrePersonnel horsSujet = Enseignant(Guid.NewGuid());
        MembrePersonnel seulementB1 = Enseignant(_allemand.Id);
        seulementB1.DefinirNiveaux(_allemand.Id, [Niveau.B1]);

        Resultat<SessionDto> autreLangue = await Creer().ExecuterAsync(CoursA1(new ReglagesSession(Le6Janvier, EnseignantId: horsSujet.Id)));
        Resultat<SessionDto> autreNiveau = await Creer().ExecuterAsync(CoursA1(new ReglagesSession(Le6Janvier, EnseignantId: seulementB1.Id)));

        Assert.All([autreLangue, autreNiveau], r => Assert.Equal("saisie-invalide", r.Erreur!.Code));
        Assert.Empty(_sessions.Sessions);
    }

    [Fact]
    public async Task Un_creneau_retire_reste_sur_ses_sessions_mais_ne_se_choisit_plus()
    {
        ReglagesSession leMatin = new(Le6Janvier, CreneauId: _matin.Id);
        Guid id = (await Creer().ExecuterAsync(CoursA1(leMatin))).Valeur!.Id;
        await new ChangerEtatCreneau(_creneaux, _uniteDeTravail).ExecuterAsync(_matin.Id, actif: false);

        Resultat<SessionDto> nouvelle = await Creer().ExecuterAsync(CoursA1(leMatin));
        Resultat<SessionDto> existante = await Modifier().ExecuterAsync(id, leMatin with { Places = 12 });

        Assert.Equal("conflit", nouvelle.Erreur!.Code);
        Assert.Equal("Matin", existante.Valeur!.Creneau!.Nom);
    }

    [Fact]
    public async Task Deplacer_une_session_deplace_ses_inscrits_et_leurs_echeances()
    {
        Guid id = (await Creer().ExecuterAsync(CoursA1())).Valeur!.Id;
        Inscription aicha = Inscrire(id);

        Resultat<SessionDto> resultat = await Modifier().ExecuterAsync(
            id, new ReglagesSession(new DateOnly(2027, 1, 13), new DateOnly(2027, 2, 24)));

        Assert.True(resultat.EstSucces);
        Assert.Equal((new DateOnly(2027, 1, 13), new DateOnly(2027, 2, 24)), (aicha.DateDebut, aicha.DateFinNiveau));
        Assert.Contains(id, _sessions.Verrouillees);
    }

    [Fact]
    public async Task La_fiche_liste_les_inscrits_et_la_liste_cache_les_sessions_finies()
    {
        Guid id = (await Creer().ExecuterAsync(CoursA1())).Valeur!.Id;
        Inscrire(id, "Zoé");
        Inscrire(id, "Brice");
        Guid finie = _sessions.Cours(_akwa.Id, _allemand.Id, Niveau.A1, new DateOnly(2026, 9, 1), semaines: 6);

        FicheSessionDto fiche = (await new ObtenirSession(_sessions, _inscriptions, _apprenants, Description(), _horloge, Secretaire).ExecuterAsync(id)).Valeur!;
        ListerSessions lister = new(_sessions, Description(), _horloge, Secretaire);

        Assert.Equal(["Brice", "Zoé"], fiche.Inscrits.Select(i => i.Prenom));
        Assert.Equal(2, fiche.Session.PlacesPrises);
        Assert.Equal([id], (await lister.ExecuterAsync(null, avecTerminees: false)).Select(s => s.Id));
        Assert.Equal([id, finie], (await lister.ExecuterAsync(null, avecTerminees: true)).Select(s => s.Id));
    }

    [Fact]
    public async Task On_passe_du_matin_au_soir_s_il_reste_une_place()
    {
        Guid matin = (await Creer().ExecuterAsync(CoursA1())).Valeur!.Id;
        Guid soir = (await Creer().ExecuterAsync(CoursA1(new ReglagesSession(Le6Janvier, Places: 1)))).Valeur!.Id;
        Inscription aicha = Inscrire(matin);
        Inscription zoe = Inscrire(matin, "Zoé");
        ChangerDeCreneau changer = new(_inscriptions, _sessions, _uniteDeTravail, _horloge, Secretaire);

        Resultat<InscriptionDto> premiere = await changer.ExecuterAsync(aicha.Id, soir);
        Resultat<InscriptionDto> seconde = await changer.ExecuterAsync(zoe.Id, soir);

        Assert.Equal(soir, premiere.Valeur!.SessionId);
        Assert.Contains("complète", seconde.Erreur!.Message);
        Assert.Equal(1, _uniteDeTravail.TransactionsAnnulees);
    }

    [Fact]
    public async Task Un_examen_ou_un_creneau_ne_se_cree_pas_deux_fois()
    {
        Application.Examens.CreerExamen creerExamen = new(_examens, _langues, _uniteDeTravail);
        CreerCreneau creerCreneau = new(_creneaux, _uniteDeTravail);

        Assert.Equal("conflit", (await creerExamen.ExecuterAsync(new(" goethe-zertifikat b1", null, _allemand.Id, Niveau.B1))).Erreur!.Code);
        Assert.True((await creerExamen.ExecuterAsync(new("Goethe-Zertifikat B1", null, _allemand.Id, Niveau.B2))).EstSucces);
        Assert.Equal("conflit", (await creerCreneau.ExecuterAsync(new("matin", new TimeOnly(9, 0), new TimeOnly(11, 0)))).Erreur!.Code);
    }

    // ---------- Supprimer une session créée par erreur ----------

    private SupprimerSession Supprimer(FauxPerimetre? qui = null) => new(_sessions, _inscriptions, _uniteDeTravail, qui ?? FauxPerimetre.Tous);

    [Fact]
    public async Task Une_session_qui_n_a_jamais_eu_d_inscrit_est_supprimee()
    {
        Guid id = (await Creer().ExecuterAsync(CoursA1())).Valeur!.Id;

        Resultat<bool> resultat = await Supprimer(Secretaire).ExecuterAsync(id);

        Assert.True(resultat.EstSucces);
        Assert.Empty(_sessions.Sessions);
        Assert.Contains(id, _sessions.Verrouillees);
    }

    [Fact]
    public async Task Une_session_qui_a_eu_un_inscrit_meme_annule_est_gardee()
    {
        Guid id = (await Creer().ExecuterAsync(CoursA1())).Valeur!.Id;
        Inscription dossier = Inscription.CreerPourCours(
            Guid.NewGuid(), _sessions.Sessions.Single(), _tarifs.Tarifs.Single(), Montant.Creer(10_000m), Le6Janvier);
        dossier.Annuler("Erreur de saisie", Le6Janvier);
        _inscriptions.Ajouter(dossier);

        Resultat<bool> resultat = await Supprimer().ExecuterAsync(id);

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Single(_sessions.Sessions);
    }

    [Fact]
    public async Task Une_secretaire_ne_supprime_pas_la_session_d_un_autre_site()
    {
        Guid id = (await Creer().ExecuterAsync(CoursA1())).Valeur!.Id;

        Assert.Equal("introuvable", (await Supprimer(new FauxPerimetre(_bastos.Id)).ExecuterAsync(id)).Erreur!.Code);
        Assert.Single(_sessions.Sessions);
    }
}
