using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Encaissements;
using Shwo.Application.Impayes;
using Shwo.Application.Inscriptions;
using Shwo.Application.Referentiel;
using Shwo.Application.Sessions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Le même visage partout : chaque liste qui nomme une personne dit aussi si elle a une photo, et de quand elle date.
/// </summary>
public class PhotosDesListesTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly DateTimeOffset LePhotographe = new(2027, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxSessionDepot _sessions = new();
    private readonly FauxMembrePersonnelDepot _personnel = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly Langue _anglais = Langue.Creer("Anglais", "en");

    // Le 20 mai 2027 : les frais dus depuis mars sont en retard.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    public PhotosDesListesTests()
    {
        _langues.Ajouter(_anglais);
        _tarifs.Ajouter(Tarif.Creer(_anglais.Id, Akwa, Niveau.B1, Montant.Creer(25_000m)));
    }

    /// <summary>Aïcha a une photo, Zoé n'en a pas. Chacune a payé un peu, et doit encore.</summary>
    private Guid InscrireAichaEtZoe()
    {
        Guid session = _sessions.Cours(Akwa, _anglais.Id, Niveau.B1, new DateOnly(2027, 3, 20), semaines: 4);
        Inscrire(session, "Aïcha", LePhotographe);
        Inscrire(session, "Zoé", null);
        return session;
    }

    private void Inscrire(Guid sessionId, string prenom, DateTimeOffset? photo)
    {
        Apprenant apprenant = Apprenant.Creer("Mbarga", prenom, Telephone.Creer("677123456"), null, LangueInterface.Francais, Akwa);
        apprenant.NoterPhoto(photo);
        _apprenants.Ajouter(apprenant);

        DateOnly debut = new(2027, 3, 20);
        Inscription inscription = Inscription.CreerPourCours(
            apprenant.Id, _sessions.Sessions.Single(s => s.Id == sessionId), _tarifs.Tarifs[0], Montant.Creer(10_000m), debut);
        inscription.EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.Especes, null, debut);
        _inscriptions.Ajouter(inscription);
    }

    private static void VerifierLesPhotos(IEnumerable<(string Prenom, DateTimeOffset? Photo)> personnes) =>
        Assert.Equal([("Aïcha", LePhotographe), ("Zoé", null)], personnes.OrderBy(p => p.Prenom, StringComparer.Ordinal));

    [Fact]
    public async Task Le_registre_des_inscriptions()
    {
        InscrireAichaEtZoe();

        PageInscriptionsDto page = await new ListerInscriptions(_apprenants, _inscriptions, _horloge, FauxPerimetre.Tous)
            .ExecuterAsync(new ListerInscriptionsRequete(Akwa));

        VerifierLesPhotos(page.Lignes.Select(l => (l.Prenom, l.PhotoModifieeLe)));
    }

    [Fact]
    public async Task Les_encaissements()
    {
        InscrireAichaEtZoe();

        PageEncaissementsDto page = (await new ListerEncaissements(
                _apprenants, _inscriptions, new FauxVenteComptoirDepot(), new FauxClientDepot(), FauxPerimetre.Tous)
            .ExecuterAsync(new ListerEncaissementsRequete(Akwa))).Valeur!;

        VerifierLesPhotos(page.Lignes.Select(l => (l.Prenom, l.PhotoModifieeLe)));
    }

    [Fact]
    public async Task L_assistant_d_encaissement()
    {
        InscrireAichaEtZoe();

        IReadOnlyList<ApprenantAEncaisserDto> liste = (await new ListerAEncaisser(_apprenants, _inscriptions, _horloge, FauxPerimetre.Tous)
            .ExecuterAsync(new ListerAEncaisserRequete(Akwa, _anglais.Id, Niveau.B1))).Valeur!;

        VerifierLesPhotos(liste.Select(l => (l.Prenom, l.PhotoModifieeLe)));
    }

    [Fact]
    public async Task Les_impayes()
    {
        InscrireAichaEtZoe();

        ListeImpayesDto liste = await new ListerImpayes(_apprenants, _inscriptions, _horloge, FauxPerimetre.Tous)
            .ExecuterAsync(new ListerImpayesRequete(Akwa));

        VerifierLesPhotos(liste.Dossiers.Select(l => (l.Prenom, l.PhotoModifieeLe)));
    }

    [Fact]
    public async Task Les_inscrits_d_une_session()
    {
        Guid session = InscrireAichaEtZoe();
        DescriptionSessions description = new(
            new FauxExamenDepot(), new FauxCreneauDepot(), _personnel, _tarifs, _inscriptions, new FauxJourFermeDepot(), _horloge);

        FicheSessionDto fiche = (await new ObtenirSession(_sessions, _inscriptions, _apprenants, description, _horloge, FauxPerimetre.Tous)
            .ExecuterAsync(session)).Valeur!;

        VerifierLesPhotos(fiche.Inscrits.Select(l => (l.Prenom, l.PhotoModifieeLe)));
    }

    [Fact]
    public async Task Les_enseignants_d_une_langue()
    {
        Embaucher("Aïcha", LePhotographe);
        Embaucher("Zoé", null);

        IReadOnlyList<EnseignantLangueDto> liste = (await new ListerEnseignantsLangue(_langues, _personnel, FauxPerimetre.Tous)
            .ExecuterAsync(_anglais.Id)).Valeur!;

        VerifierLesPhotos(liste.Select(l => (l.Prenom, l.PhotoModifieeLe)));
    }

    private void Embaucher(string prenom, DateTimeOffset? photo)
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Fotso", prenom, Telephone.Creer("677000111"), null, RolePersonnel.Enseignant, Akwa, [_anglais.Id], _horloge.GetUtcNow());
        membre.NoterPhoto(photo);
        _personnel.Ajouter(membre);
    }
}
