using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Apprenants;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Plateforme;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Le menu « ⋮ » de la liste : modifier la fiche (secrétariat) et archiver l'apprenant (directeur).
/// </summary>
public class ModifierArchiverApprenantTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxServiceIdentite _identite = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // Le 20 mai 2027.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Tarif _anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));

    private readonly Apprenant _aicha;

    public ModifierArchiverApprenantTests()
    {
        _aicha = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Akwa);
        _apprenants.Ajouter(_aicha);
    }

    private ModifierApprenant Modifier(Guid? siteImpose = null) =>
        new(_apprenants, _uniteDeTravail, new FauxPerimetre(siteImpose), new FausseUniciteEmail(), _horloge);

    private ArchiverApprenant Archiver(Guid? siteImpose = null) =>
        new(_apprenants, _inscriptions, _identite, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose));

    private ModifierApprenantCommande Commande(Guid? id = null, string telephone = "699 00 11 22", ProfilApprenantDto? profil = null) =>
        new(id ?? _aicha.Id, "Mbarga Ndzi", "Aïcha Laure", telephone, "aicha@exemple.cm", LangueInterface.Anglais, profil ?? Profils.Majeur);

    private Inscription Inscrire(DateOnly debut, decimal paye)
    {
        Inscription inscription = Inscription.Creer(_aicha.Id, Akwa, _anglaisB1, Montant.Creer(10_000m), debut, 4);
        inscription.EnregistrerPaiement(Montant.Creer(paye), ModePaiement.Especes, null, debut);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    // ---------- Modifier ----------

    [Fact]
    public async Task La_fiche_est_modifiee_et_sauvegardee()
    {
        Resultat<ApprenantDto> resultat = await Modifier().ExecuterAsync(Commande());

        Assert.True(resultat.EstSucces);
        Assert.Equal("Mbarga Ndzi", resultat.Valeur!.Nom);
        Assert.Equal("Aïcha Laure", _aicha.Prenom);
        Assert.Equal("+237699001122", _aicha.Telephone.Valeur);
        Assert.Equal("aicha@exemple.cm", _aicha.Email);
        Assert.Equal(LangueInterface.Anglais, _aicha.LangueInterface);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_apprenant_inconnu_est_introuvable()
    {
        Resultat<ApprenantDto> resultat = await Modifier().ExecuterAsync(Commande(Guid.NewGuid()));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_secretaire_ne_peut_pas_modifier_un_apprenant_d_un_autre_site()
    {
        Resultat<ApprenantDto> resultat = await Modifier(siteImpose: Bastos).ExecuterAsync(Commande());

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal("Mbarga", _aicha.Nom);
    }

    [Fact]
    public async Task Un_apprenant_archive_ne_peut_plus_etre_modifie()
    {
        _aicha.Archiver(_horloge.GetUtcNow());

        Resultat<ApprenantDto> resultat = await Modifier().ExecuterAsync(Commande());

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal("Mbarga", _aicha.Nom);
    }

    [Fact]
    public async Task Une_saisie_invalide_remonte_en_exception_sans_rien_sauvegarder()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Modifier().ExecuterAsync(Commande(telephone: "123")));

        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Modifier_complete_une_fiche_ancienne_qui_n_avait_pas_de_piece()
    {
        Assert.Null(_aicha.Piece);

        Resultat<ApprenantDto> resultat = await Modifier().ExecuterAsync(Commande());

        Assert.Equal("123456789", resultat.Valeur!.Profil.Piece!.Numero);
        Assert.Equal(new DateOnly(1998, 4, 12), _aicha.EtatCivil!.DateNaissance);
    }

    [Fact]
    public async Task Un_profil_refuse_ne_change_rien_a_la_fiche()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Modifier().ExecuterAsync(Commande(profil: Profils.Majeur with { Piece = null })));

        Assert.Equal("Mbarga", _aicha.Nom);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    // ---------- Archiver ----------

    [Fact]
    public async Task Un_apprenant_sans_formation_ni_dette_est_archive()
    {
        Resultat<ApprenantDto> resultat = await Archiver().ExecuterAsync(_aicha.Id);

        Assert.True(resultat.EstSucces);
        Assert.Equal(_horloge.GetUtcNow(), _aicha.ArchiveLe);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_apprenant_dont_la_formation_terminee_est_soldee_est_archive()
    {
        Inscription inscription = Inscrire(new DateOnly(2027, 1, 4), paye: 35_000m);
        inscription.Terminer(new DateOnly(2027, 1, 20));

        Resultat<ApprenantDto> resultat = await Archiver().ExecuterAsync(_aicha.Id);

        Assert.True(resultat.EstSucces);
        Assert.True(_aicha.EstArchive);
    }

    [Fact]
    public async Task Un_apprenant_qui_suit_encore_une_formation_n_est_pas_archive()
    {
        Inscrire(new DateOnly(2027, 5, 3), paye: 35_000m);

        Resultat<ApprenantDto> resultat = await Archiver().ExecuterAsync(_aicha.Id);

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("formation en cours", resultat.Erreur.Message);
        Assert.False(_aicha.EstArchive);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_apprenant_qui_doit_encore_de_l_argent_n_est_pas_archive()
    {
        Inscription inscription = Inscrire(new DateOnly(2027, 1, 4), paye: 10_000m);
        inscription.Terminer(new DateOnly(2027, 1, 20));

        Resultat<ApprenantDto> resultat = await Archiver().ExecuterAsync(_aicha.Id);

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("reste à payer", resultat.Erreur.Message);
        Assert.False(_aicha.EstArchive);
    }

    [Fact]
    public async Task Archiver_desactive_le_compte_de_l_espace_apprenant()
    {
        await _identite.CreerCompteApprenantAsync("aicha@exemple.cm", "MotDePasse123", _aicha.Id, Akwa, default);

        await Archiver().ExecuterAsync(_aicha.Id);

        Assert.False(Assert.Single(_identite.Comptes).Actif);
    }

    [Fact]
    public async Task Un_apprenant_d_un_autre_site_ou_deja_archive_est_introuvable()
    {
        Resultat<ApprenantDto> autreSite = await Archiver(siteImpose: Bastos).ExecuterAsync(_aicha.Id);
        Assert.Equal("introuvable", autreSite.Erreur!.Code);

        _aicha.Archiver(_horloge.GetUtcNow());
        Resultat<ApprenantDto> dejaArchive = await Archiver().ExecuterAsync(_aicha.Id);
        Assert.Equal("introuvable", dejaArchive.Erreur!.Code);
    }

    // ---------- Liste et recherche ----------

    [Fact]
    public async Task Un_apprenant_archive_disparait_de_la_liste_et_de_la_recherche()
    {
        Apprenant paul = Apprenant.Creer("Mbarga", "Paul", Telephone.Creer("677654321"), null, LangueInterface.Francais, Akwa);
        _apprenants.Ajouter(paul);
        await Archiver().ExecuterAsync(_aicha.Id);

        PageApprenantsDto page = await new ListerApprenants(_apprenants, _inscriptions, _horloge, FauxPerimetre.Tous)
            .ExecuterAsync(new ListerApprenantsRequete(Akwa));
        IReadOnlyList<ApprenantDto> trouves = await new RechercherApprenants(_apprenants, FauxPerimetre.Tous)
            .ExecuterAsync(new RechercherApprenantsRequete("mbarga", Akwa));

        Assert.Equal(paul.Id, Assert.Single(page.Apprenants).Id);
        Assert.Equal(1, page.Indicateurs.Total);
        Assert.Equal(paul.Id, Assert.Single(trouves).Id);
    }

    // ---------- Archivés : les retrouver, les remettre ----------

    private ListerApprenants Lister(Guid? siteImpose = null) =>
        new(_apprenants, _inscriptions, _horloge, new FauxPerimetre(siteImpose));

    private RemettreApprenant Remettre(LimitesDuForfait? limites = null, Guid? siteImpose = null) =>
        new(_apprenants, limites ?? FauxForfait.SansLimite(), _uniteDeTravail, new FauxPerimetre(siteImpose));

    [Fact]
    public async Task Le_directeur_retrouve_les_archives_et_eux_seuls()
    {
        _apprenants.Ajouter(Apprenant.Creer("Mbarga", "Paul", Telephone.Creer("677654321"), null, LangueInterface.Francais, Akwa));
        _aicha.Archiver(_horloge.GetUtcNow());

        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, "mbarga", Situation: SituationApprenant.Archive));

        LigneApprenantDto ligne = Assert.Single(page.Apprenants);
        Assert.Equal((_aicha.Id, SituationApprenant.Archive), (ligne.Id, ligne.Situation));
        Assert.Equal(1, page.Indicateurs.Total);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_pas_les_archives()
    {
        _aicha.Archiver(_horloge.GetUtcNow());

        Assert.Empty((await Lister(siteImpose: Akwa).ExecuterAsync(
            new ListerApprenantsRequete(Akwa, Situation: SituationApprenant.Archive))).Apprenants);
    }

    [Fact]
    public async Task Un_archive_remis_revient_dans_la_liste_son_espace_reste_ferme()
    {
        await _identite.CreerCompteApprenantAsync("aicha@exemple.cm", "MotDePasse123", _aicha.Id, Akwa, default);
        await Archiver().ExecuterAsync(_aicha.Id);

        Resultat<ApprenantDto> resultat = await Remettre().ExecuterAsync(_aicha.Id);

        Assert.True(resultat.EstSucces);
        Assert.False(_aicha.EstArchive);
        Assert.Equal(_aicha.Id, Assert.Single((await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa))).Apprenants).Id);
        Assert.False(Assert.Single(_identite.Comptes).Actif);
    }

    [Fact]
    public async Task On_ne_remet_que_quelqu_un_d_archive_et_dans_la_limite_du_forfait()
    {
        Assert.Equal("introuvable", (await Remettre().ExecuterAsync(_aicha.Id)).Erreur!.Code);

        _aicha.Archiver(_horloge.GetUtcNow());
        FauxForfait plein = new(new LimitesForfait(1, 1, 1, null, null)) { Usage = new UsageCentre(1, 1, 1, 1) };

        Assert.False((await Remettre(plein.Limites).ExecuterAsync(_aicha.Id)).EstSucces);
        Assert.True(_aicha.EstArchive);
    }
}
