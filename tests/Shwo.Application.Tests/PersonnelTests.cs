using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Personnel;
using Shwo.Application.Securite;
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
        new(_membres, _langues, _uniteDeTravail, new FausseUniciteEmail(), new FauxCentreCourant(Guid.NewGuid()), _horloge);

    private readonly FauxServiceIdentite _identite = new();

    private ChangerPosteMembrePersonnel ChangerPoste() => new(_membres, _sites, _langues, _uniteDeTravail, _identite, _unicite, new FauxCentreCourant(_centre));

    private readonly FausseUniciteEmail _unicite = new();
    private readonly Guid _centre = Guid.NewGuid();

    private ChangerActivationMembrePersonnel ChangerActivation() => new(_membres, _uniteDeTravail, _identite, FauxForfait.SansLimite());

    /// <summary>Le compte de connexion du membre, lié à sa fiche comme après une invitation acceptée.</summary>
    private FauxServiceIdentite.Compte CompteLie(MembrePersonnel membre, string role, Site? site)
    {
        FauxServiceIdentite.Compte compte = new(Guid.NewGuid(), $"{membre.Prenom}@shwo.cm", "MotDePasse1!", role, site?.Id)
        {
            MembrePersonnelId = membre.Id,
        };
        _identite.Comptes.Add(compte);
        return compte;
    }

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
        langues.Length == 0 ? [_anglais.Id, _allemand.Id] : langues,
        Profils.Personnel);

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

    [Theory]
    [InlineData("fiche@shwo.cm")]
    [InlineData("compte@shwo.cm")]
    public async Task Un_membre_dont_l_adresse_sert_dans_un_autre_centre_n_est_pas_promu_directeur(string partagee)
    {
        MembrePersonnel marie = MembrePersonnel.Creer(
            "Ngo", "Marie", Telephone.Creer("677000111"), "fiche@shwo.cm", RolePersonnel.Secretaire, _akwa.Id, [], _horloge.GetUtcNow());
        _membres.Ajouter(marie);
        _identite.Comptes.Add(new(Guid.NewGuid(), "compte@shwo.cm", "MotDePasse1!", Roles.Secretaire, _akwa.Id) { MembrePersonnelId = marie.Id });
        _unicite.Ajouter(partagee, new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), Guid.NewGuid()));

        Resultat<MembrePersonnelDto> resultat = await ChangerPoste().ExecuterAsync(
            new ChangerPosteMembrePersonnelCommande(marie.Id, RolePersonnel.Directeur, null, []));

        Assert.Equal(ControleEmail.MessageDirecteur, resultat.Erreur!.Message);
        Assert.Equal(RolePersonnel.Secretaire, marie.Role);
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
            abena.Id, "Abena Mvogo", "Jules", "+237 655 44 33 22", null, [_allemand.Id], Profils.Personnel));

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
            Guid.NewGuid(), "X", "Y", "677123456", null, [_anglais.Id], Profils.Personnel));
        Resultat<MembrePersonnelDto> langue = await Modifier().ExecuterAsync(new ModifierMembrePersonnelCommande(
            abena.Id, "X", "Y", "677123456", null, [Guid.NewGuid()], Profils.Personnel));

        Assert.Equal("introuvable", inconnu.Erreur!.Code);
        Assert.Equal("introuvable", langue.Erreur!.Code);
        Assert.Equal("Abena", abena.Nom);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_fiche_ancienne_reste_valable_et_se_complete_a_la_premiere_modification()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant);
        FauxServiceIdentite.Compte compte = CompteLie(abena, Roles.Enseignant, _akwa);

        // Sans pièce ni contrat, on la lit et on change son poste ; seul « Modifier » les demande.
        Resultat<MembrePersonnelDto> lue = await new ObtenirMembrePersonnel(_membres).ExecuterAsync(abena.Id);
        Assert.Null(lue.Valeur!.Dossier!.Piece);
        Assert.Null(lue.Valeur.Dossier.Contrat);
        Assert.True((await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            abena.Id, RolePersonnel.Enseignant, _bastos.Id, [_anglais.Id]))).EstSucces);
        Assert.True(compte.Actif);

        ModifierMembrePersonnelCommande correction = new(abena.Id, "Abena Mvogo", "Jules", "677123456", null, [_anglais.Id], null);
        await Assert.ThrowsAsync<ArgumentException>(() => Modifier().ExecuterAsync(correction));
        Assert.Equal("Abena", abena.Nom);

        Assert.True((await Modifier().ExecuterAsync(correction with { Dossier = Profils.Personnel })).EstSucces);
        Assert.Equal(TypeContrat.Cdi, abena.Contrat!.Type);
    }

    [Fact]
    public async Task La_liste_et_les_reponses_d_enregistrement_ne_portent_pas_le_dossier()
    {
        Resultat<MembrePersonnelDto> cree = await Enregistrer().ExecuterAsync(NouvelEnseignant());
        PagePersonnelDto page = await Lister().ExecuterAsync(new ListerPersonnelRequete(null));

        Assert.Null(cree.Valeur!.Dossier);
        Assert.Null(Assert.Single(page.Membres).Dossier);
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

    [Fact]
    public async Task Un_enseignant_devenu_secretaire_se_connecte_comme_secretaire()
    {
        MembrePersonnel armand = Ajouter("Fotso", "Armand", RolePersonnel.Enseignant, _akwa);
        FauxServiceIdentite.Compte compte = CompteLie(armand, Roles.Enseignant, _akwa);
        string ancienTampon = compte.Tampon;

        Resultat<MembrePersonnelDto> resultat = await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            armand.Id, RolePersonnel.Secretaire, _akwa.Id, []));

        Assert.True(resultat.EstSucces);
        Assert.Equal(Roles.Secretaire, compte.Role);
        Assert.Equal(_akwa.Id, compte.SiteId);
        // Sa session d'enseignant est coupée : à la prochaine connexion, il a ses droits de secrétaire.
        Assert.NotEqual(ancienTampon, compte.Tampon);
    }

    [Fact]
    public async Task Une_mutation_change_aussi_le_site_du_compte()
    {
        MembrePersonnel marie = Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire, _akwa);
        FauxServiceIdentite.Compte compte = CompteLie(marie, Roles.Secretaire, _akwa);

        await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            marie.Id, RolePersonnel.Secretaire, _bastos.Id, []));

        Assert.Equal(Roles.Secretaire, compte.Role);
        Assert.Equal(_bastos.Id, compte.SiteId);
    }

    [Fact]
    public async Task Un_membre_promu_directeur_a_un_compte_de_directeur_sans_site()
    {
        MembrePersonnel marie = Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire, _akwa);
        FauxServiceIdentite.Compte compte = CompteLie(marie, Roles.Secretaire, _akwa);

        await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            marie.Id, RolePersonnel.Directeur, null, []));

        Assert.Equal(Roles.Directeur, compte.Role);
        Assert.Null(compte.SiteId);
    }

    [Fact]
    public async Task Un_compte_cree_avant_le_lien_suit_aussi_le_poste_par_l_adresse_de_la_fiche()
    {
        MembrePersonnel armand = MembrePersonnel.Creer(
            "Fotso", "Armand", Telephone.Creer("677123456"), "armand@shwo.cm",
            RolePersonnel.Enseignant, _akwa.Id, [_anglais.Id], _horloge.GetUtcNow());
        _membres.Ajouter(armand);
        FauxServiceIdentite.Compte compte = new(Guid.NewGuid(), "Armand@Shwo.cm", "MotDePasse1!", Roles.Enseignant, _akwa.Id);
        _identite.Comptes.Add(compte);

        await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            armand.Id, RolePersonnel.Secretaire, _akwa.Id, []));

        Assert.Equal(Roles.Secretaire, compte.Role);
    }

    [Fact]
    public async Task Changer_le_poste_d_un_membre_sans_compte_ne_cree_pas_de_compte()
    {
        MembrePersonnel marie = Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire, _akwa);

        Resultat<MembrePersonnelDto> resultat = await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            marie.Id, RolePersonnel.Enseignant, _akwa.Id, [_anglais.Id]));

        Assert.True(resultat.EstSucces);
        Assert.Empty(_identite.Comptes);
    }

    [Fact]
    public async Task Un_poste_refuse_ne_touche_pas_au_compte()
    {
        MembrePersonnel marie = Ajouter("Eto'o", "Marie", RolePersonnel.Secretaire, _akwa);
        FauxServiceIdentite.Compte compte = CompteLie(marie, Roles.Secretaire, _akwa);
        string ancienTampon = compte.Tampon;

        await ChangerPoste().ExecuterAsync(new ChangerPosteMembrePersonnelCommande(
            marie.Id, RolePersonnel.Secretaire, Guid.NewGuid(), []));

        Assert.Equal(_akwa.Id, compte.SiteId);
        Assert.Equal(ancienTampon, compte.Tampon);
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

    [Fact]
    public async Task Un_membre_desactive_ne_peut_plus_se_connecter()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant);
        FauxServiceIdentite.Compte compte = CompteLie(abena, Roles.Enseignant, _akwa);

        await ChangerActivation().ExecuterAsync(abena.Id, actif: false);

        Assert.False(compte.Actif);
        Assert.Null(await _identite.VerifierAsync(compte.Email, "MotDePasse1!", CancellationToken.None));
    }

    [Fact]
    public async Task Un_membre_reactive_retrouve_son_compte()
    {
        MembrePersonnel abena = Ajouter("Abena", "Jules", RolePersonnel.Enseignant);
        FauxServiceIdentite.Compte compte = CompteLie(abena, Roles.Enseignant, _akwa);
        await ChangerActivation().ExecuterAsync(abena.Id, actif: false);

        await ChangerActivation().ExecuterAsync(abena.Id, actif: true);

        Assert.True(compte.Actif);
    }
}
