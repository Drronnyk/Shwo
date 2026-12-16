using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Personnel;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// L'onglet Personnel du directeur : enregistrer, lister, voir, modifier, changer de poste, désactiver.
/// </summary>
public class PersonnelTests
{
    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 30, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Langue _anglais = Langue.Creer("Anglais", "en");
    private readonly Langue _allemand = Langue.Creer("Allemand", "de");

    public PersonnelTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
        _langues.Ajouter(_anglais);
        _langues.Ajouter(_allemand);
    }

    private EnregistrerMembrePersonnel Enregistrer() => new(_membres, _sites, _langues, _uniteDeTravail, _horloge, new FausseUniciteEmail(), new FauxCentreCourant(Guid.NewGuid()));

    private ModifierMembrePersonnel Modifier() =>
        new(_membres, _langues, _uniteDeTravail, new FausseUniciteEmail(), new FauxCentreCourant(Guid.NewGuid()));

    private ChangerPosteMembrePersonnel ChangerPoste() => new(_membres, _sites, _langues, _uniteDeTravail);

    private ChangerActivationMembrePersonnel ChangerActivation() => new(_membres, _uniteDeTravail);

    private ListerPersonnel Lister() => new(_membres);

    private MembrePersonnel Ajouter(
        string nom,
        string prenom,
        RolePersonnel role,
        Site? site = null,
        string telephone = "677123456",
        bool actif = true)
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            nom,
            prenom,
            Telephone.Creer(telephone),
            null,
            role,
            role == RolePersonnel.Directeur ? null : (site ?? _akwa).Id,
            role == RolePersonnel.Enseignant ? [_anglais.Id] : [],
            _horloge.GetUtcNow());
        if (!actif)
        {
            membre.Desactiver();
        }

        _membres.Ajouter(membre);
        return membre;
    }

    private EnregistrerMembrePersonnelCommande NouvelEnseignant(Guid? siteId = null, params Guid[] langues) => new(
        "Ngo Bayiha",
        "Esther",
        "+237 699 00 11 22",
        "Esther@Exemple.cm",
        RolePersonnel.Enseignant,
        siteId ?? _akwa.Id,
        langues.Length == 0 ? [_anglais.Id, _allemand.Id] : langues);

    // ---------- Enregistrer ----------

    [Fact]
    public async Task Un_enseignant_est_enregistre_avec_ses_langues_et_arrive_maintenant()
    {
        Resultat<MembrePersonnelDto> resultat = await Enregistrer().ExecuterAsync(NouvelEnseignant());

        Assert.True(resultat.EstSucces);
        MembrePersonnelDto dto = resultat.Valeur!;
        Assert.Equal("Ngo Bayiha", dto.Nom);
        Assert.Equal("esther@exemple.cm", dto.Email);
        Assert.Equal(RolePersonnel.Enseignant, dto.Role);
        Assert.Equal(_akwa.Id, dto.SiteId);
        Assert.Equal([_anglais.Id, _allemand.Id], dto.LanguesEnseignees);
        Assert.Equal(_horloge.GetUtcNow(), dto.ArriveLe);
        Assert.True(dto.Actif);
        Assert.Single(_membres.Membres);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_directeur_n_a_ni_site_ni_langues_meme_si_on_en_envoie()
    {
        EnregistrerMembrePersonnelCommande commande = NouvelEnseignant() with { Role = RolePersonnel.Directeur };

        Resultat<MembrePersonnelDto> resultat = await Enregistrer().ExecuterAsync(commande);

        Assert.True(resultat.EstSucces);
        Assert.Null(resultat.Valeur!.SiteId);
        Assert.Empty(resultat.Valeur.LanguesEnseignees);
    }

    [Fact]
    public async Task Un_site_inconnu_est_introuvable()
    {
        Resultat<MembrePersonnelDto> resultat = await Enregistrer().ExecuterAsync(NouvelEnseignant(Guid.NewGuid()));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Empty(_membres.Membres);
    }

    [Fact]
    public async Task Une_langue_inconnue_est_introuvable()
    {
        Resultat<MembrePersonnelDto> resultat = await Enregistrer()
            .ExecuterAsync(NouvelEnseignant(_akwa.Id, _anglais.Id, Guid.NewGuid()));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Empty(_membres.Membres);
    }

    [Fact]
    public async Task Une_secretaire_sans_site_est_refusee_par_le_domaine()
    {
        EnregistrerMembrePersonnelCommande commande = NouvelEnseignant() with
        {
            Role = RolePersonnel.Secretaire,
            SiteId = null,
        };

        await Assert.ThrowsAsync<ArgumentException>(() => Enregistrer().ExecuterAsync(commande));
        Assert.Empty(_membres.Membres);
    }

    // ---------- Lister ----------

    [Fact]
    public async Task La_liste_d_un_site_montre_son_personnel_et_les_directeurs_tries_par_nom()
    {
        Ajouter("Tchoumi", "Paul", RolePersonnel.Directeur);
        Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire, _akwa);
        Ajouter("Abena", "Jules", RolePersonnel.Enseignant, _akwa);
        Ajouter("Biya", "Luc", RolePersonnel.Enseignant, _bastos);

        PagePersonnelDto page = await Lister().ExecuterAsync(new ListerPersonnelRequete(_akwa.Id));

        Assert.Equal(["Abena", "Eto'o", "Tchoumi"], page.Membres.Select(m => m.Nom));
        Assert.Equal(3, page.Indicateurs.Total);
    }

    [Fact]
    public async Task Sans_site_la_liste_montre_tout_le_personnel()
    {
        Ajouter("Abena", "Jules", RolePersonnel.Enseignant, _akwa);
        Ajouter("Biya", "Luc", RolePersonnel.Enseignant, _bastos);

        PagePersonnelDto page = await Lister().ExecuterAsync(new ListerPersonnelRequete(null));

        Assert.Equal(2, page.TotalFiltre);
    }

    [Fact]
    public async Task Les_indicateurs_comptent_le_site_entier_quels_que_soient_les_filtres()
    {
        Ajouter("Tchoumi", "Paul", RolePersonnel.Directeur);
        Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire);
        Ajouter("Abena", "Jules", RolePersonnel.Enseignant);
        Ajouter("Fouda", "Anne", RolePersonnel.Enseignant, actif: false);

        PagePersonnelDto page = await Lister().ExecuterAsync(
            new ListerPersonnelRequete(_akwa.Id, Role: RolePersonnel.Secretaire));

        Assert.Equal(new IndicateursPersonnelDto(Total: 4, Secretaires: 1, Enseignants: 2, Desactives: 1), page.Indicateurs);
        Assert.Equal(["Eto'o"], page.Membres.Select(m => m.Nom));
    }

    [Fact]
    public async Task On_filtre_par_statut_et_on_cherche_sans_accents_ni_majuscules()
    {
        Ajouter("Ébodé", "Hélène", RolePersonnel.Enseignant, telephone: "699887766");
        Ajouter("Ebode", "Serge", RolePersonnel.Secretaire, actif: false);
        Ajouter("Abena", "Jules", RolePersonnel.Enseignant);

        PagePersonnelDto parNom = await Lister().ExecuterAsync(
            new ListerPersonnelRequete(_akwa.Id, Texte: "ebode", Statut: StatutMembre.Actif));
        PagePersonnelDto parTelephone = await Lister().ExecuterAsync(
            new ListerPersonnelRequete(_akwa.Id, Texte: "99 88"));
        PagePersonnelDto desactives = await Lister().ExecuterAsync(
            new ListerPersonnelRequete(_akwa.Id, Statut: StatutMembre.Desactive));

        Assert.Equal(["Hélène"], parNom.Membres.Select(m => m.Prenom));
        Assert.Equal(["Hélène"], parTelephone.Membres.Select(m => m.Prenom));
        Assert.Equal(["Serge"], desactives.Membres.Select(m => m.Prenom));
    }

    [Fact]
    public async Task La_liste_est_decoupee_en_pages()
    {
        for (int i = 0; i < 17; i++)
        {
            Ajouter($"Nom{i:00}", "Prénom", RolePersonnel.Secretaire);
        }

        PagePersonnelDto page = await Lister().ExecuterAsync(new ListerPersonnelRequete(_akwa.Id, Page: 9, Taille: 15));

        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.NombreDePages);
        Assert.Equal(17, page.TotalFiltre);
        Assert.Equal(2, page.Membres.Count);
    }

    // ---------- Voir ----------

    [Fact]
    public async Task On_obtient_la_fiche_d_un_membre()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant);

        Resultat<MembrePersonnelDto> trouve = await new ObtenirMembrePersonnel(_membres).ExecuterAsync(abena.Id);
        Resultat<MembrePersonnelDto> inconnu = await new ObtenirMembrePersonnel(_membres).ExecuterAsync(Guid.NewGuid());

        Assert.Equal("Abena", trouve.Valeur!.Nom);
        Assert.Equal("introuvable", inconnu.Erreur!.Code);
    }

    // ---------- Modifier ----------

    [Fact]
    public async Task La_fiche_est_modifiee_et_sauvegardee()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant);

        Resultat<MembrePersonnelDto> resultat = await Modifier().ExecuterAsync(new ModifierMembrePersonnelCommande(
            abena.Id, "Abena Mvogo", "Jules", "+237 655 44 33 22", null, [_allemand.Id]));

        Assert.True(resultat.EstSucces);
        Assert.Equal("Abena Mvogo", abena.Nom);
        Assert.Equal([_allemand.Id], abena.LanguesEnseignees);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Modifier_un_inconnu_ou_avec_une_langue_inconnue_echoue()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant);

        Resultat<MembrePersonnelDto> inconnu = await Modifier().ExecuterAsync(new ModifierMembrePersonnelCommande(
            Guid.NewGuid(), "X", "Y", "677123456", null, [_anglais.Id]));
        Resultat<MembrePersonnelDto> langue = await Modifier().ExecuterAsync(new ModifierMembrePersonnelCommande(
            abena.Id, "X", "Y", "677123456", null, [Guid.NewGuid()]));

        Assert.Equal("introuvable", inconnu.Erreur!.Code);
        Assert.Equal("introuvable", langue.Erreur!.Code);
        Assert.Equal("Abena", abena.Nom);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    // ---------- Changer de poste ----------

    [Fact]
    public async Task Une_secretaire_devient_enseignante_a_bastos()
    {
        MembrePersonnel marie = Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire, _akwa);

        Resultat<MembrePersonnelDto> resultat = await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            marie.Id, RolePersonnel.Enseignant, _bastos.Id, [_anglais.Id]));

        Assert.True(resultat.EstSucces);
        Assert.Equal(RolePersonnel.Enseignant, marie.Role);
        Assert.Equal(_bastos.Id, marie.SiteId);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Changer_de_poste_vers_un_site_inconnu_echoue()
    {
        MembrePersonnel marie = Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire, _akwa);

        Resultat<MembrePersonnelDto> resultat = await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            marie.Id, RolePersonnel.Secretaire, Guid.NewGuid(), []));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal(_akwa.Id, marie.SiteId);
    }

    // ---------- Désactiver / réactiver ----------

    [Fact]
    public async Task On_desactive_puis_reactive_un_membre()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant);

        Resultat<MembrePersonnelDto> desactive = await ChangerActivation().ExecuterAsync(abena.Id, actif: false);
        Assert.False(desactive.Valeur!.Actif);

        Resultat<MembrePersonnelDto> reactive = await ChangerActivation().ExecuterAsync(abena.Id, actif: true);
        Assert.True(reactive.Valeur!.Actif);
        Assert.Equal(2, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Desactiver_deux_fois_est_un_conflit()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant, actif: false);

        Resultat<MembrePersonnelDto> resultat = await ChangerActivation().ExecuterAsync(abena.Id, actif: false);

        Assert.Equal("conflit", resultat.Erreur!.Code);
    }
}
