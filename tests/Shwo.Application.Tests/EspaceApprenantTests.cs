using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// US-12 : l'apprenant se connecte et voit ses inscriptions, ses paiements et son reste à payer,
/// mais jamais ceux d'un autre apprenant, même du même site.
/// </summary>
public class EspaceApprenantTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxServiceIdentite _identite = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Langue _anglais = Langue.Creer("Anglais", "en");
    private readonly Apprenant _aicha;
    private readonly Apprenant _paul;
    private readonly Inscription _inscriptionAicha;
    private readonly Inscription _inscriptionPaul;
    private readonly Paiement _paiementPaul;

    public EspaceApprenantTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
        _langues.Ajouter(_anglais);
        Tarif anglaisB1 = Tarif.Creer(_anglais.Id, Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));

        _aicha = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), "aicha@mail.cm", LangueInterface.Francais, _akwa.Id);
        _paul = Apprenant.Creer("Ngo", "Paul", Telephone.Creer("699001122"), null, LangueInterface.Anglais, _akwa.Id);
        _apprenants.Ajouter(_aicha);
        _apprenants.Ajouter(_paul);

        _inscriptionAicha = Inscription.Creer(_aicha.Id, _akwa.Id, anglaisB1, Montant.Creer(10_000m), new DateOnly(2027, 3, 1), 4);
        _inscriptionAicha.EnregistrerPaiement(Montant.Creer(20_000m), ModePaiement.Especes, null, new DateOnly(2027, 3, 1));
        _inscriptionPaul = Inscription.Creer(_paul.Id, _akwa.Id, anglaisB1, Montant.Creer(10_000m), new DateOnly(2027, 3, 1), 4);
        _paiementPaul = _inscriptionPaul.EnregistrerPaiement(Montant.Creer(35_000m), ModePaiement.Especes, null, new DateOnly(2027, 3, 1));
        _inscriptions.Ajouter(_inscriptionAicha);
        _inscriptions.Ajouter(_inscriptionPaul);
    }

    /// <summary>Le périmètre d'Aïcha connectée à son espace.</summary>
    private FauxPerimetre Aicha => new(_akwa.Id, _aicha.Id);

    [Fact]
    public async Task L_apprenant_voit_ses_inscriptions_et_son_reste_a_payer()
    {
        Resultat<IReadOnlyList<InscriptionResumeDto>> resultat =
            await new ListerInscriptionsApprenant(_apprenants, _inscriptions, _horloge, Aicha).ExecuterAsync(_aicha.Id);

        InscriptionResumeDto resume = Assert.Single(resultat.Valeur!);
        Assert.Equal(_inscriptionAicha.Id, resume.Id);
        Assert.Equal(15_000m, resume.ResteAPayer);
    }

    [Fact]
    public async Task L_apprenant_voit_sa_fiche_et_le_detail_de_son_dossier()
    {
        Resultat<ApprenantDto> fiche = await new ObtenirApprenant(_apprenants, Aicha).ExecuterAsync(_aicha.Id);
        Resultat<InscriptionDto> dossier = await new ObtenirInscription(_inscriptions, _horloge, Aicha).ExecuterAsync(_inscriptionAicha.Id);

        Assert.Equal("Aïcha", fiche.Valeur!.Prenom);
        Assert.Equal(20_000m, Assert.Single(dossier.Valeur!.Paiements).Montant);
    }

    [Fact]
    public async Task L_apprenant_ne_voit_rien_d_un_autre_apprenant_du_meme_site()
    {
        Resultat<ApprenantDto> fiche = await new ObtenirApprenant(_apprenants, Aicha).ExecuterAsync(_paul.Id);
        Resultat<IReadOnlyList<InscriptionResumeDto>> liste =
            await new ListerInscriptionsApprenant(_apprenants, _inscriptions, _horloge, Aicha).ExecuterAsync(_paul.Id);
        Resultat<InscriptionDto> dossier = await new ObtenirInscription(_inscriptions, _horloge, Aicha).ExecuterAsync(_inscriptionPaul.Id);
        Resultat<RecuDto> recu = await new ObtenirRecu(_inscriptions, _apprenants, _sites, _langues, Aicha, new FauxCentreDepot(), new FauxCentreCourant(null))
            .ExecuterAsync(_inscriptionPaul.Id, _paiementPaul.Id);

        // Comme pour un autre site : on répond « introuvable », sans révéler que le dossier existe.
        Assert.Equal("introuvable", fiche.Erreur!.Code);
        Assert.Equal("introuvable", liste.Erreur!.Code);
        Assert.Equal("introuvable", dossier.Erreur!.Code);
        Assert.Equal("introuvable", recu.Erreur!.Code);
    }

    [Fact]
    public async Task L_apprenant_retrouve_le_recu_de_son_paiement()
    {
        Paiement paiement = Assert.Single(_inscriptionAicha.Paiements);

        Resultat<RecuDto> recu = await new ObtenirRecu(_inscriptions, _apprenants, _sites, _langues, Aicha, new FauxCentreDepot(), new FauxCentreCourant(null))
            .ExecuterAsync(_inscriptionAicha.Id, paiement.Id);

        Assert.Equal("Aïcha Mbarga", recu.Valeur!.Apprenant);
    }

    // --- Création du compte par la secrétaire ---

    private CreerCompteApprenant CreerCompte(Guid? siteSecretaire) =>
        new(_apprenants, _identite, new FauxPerimetre(siteSecretaire), new FausseUniciteEmail(_identite), new FauxCentreCourant(_centre), new FauxSiteDepot());

    private readonly Guid _centre = Guid.NewGuid();

    [Fact]
    public async Task La_secretaire_cree_le_compte_avec_l_email_de_l_apprenant_par_defaut()
    {
        Resultat<Guid> resultat = await CreerCompte(_akwa.Id).ExecuterAsync(new CreerCompteApprenantCommande(_aicha.Id, null, "Apprenant2026"));

        Assert.True(resultat.EstSucces, resultat.Erreur?.Message);
        FauxServiceIdentite.Compte compte = Assert.Single(_identite.Comptes);
        Assert.Equal("aicha@mail.cm", compte.Email);
        Assert.Equal(Roles.Apprenant, compte.Role);
        Assert.Equal(_akwa.Id, compte.SiteId);
        Assert.Equal(_aicha.Id, compte.ApprenantId);
    }

    [Fact]
    public async Task Un_apprenant_sans_email_a_besoin_d_un_email_pour_son_compte()
    {
        Resultat<Guid> sansEmail = await CreerCompte(_akwa.Id).ExecuterAsync(new CreerCompteApprenantCommande(_paul.Id, null, "Apprenant2026"));
        Resultat<Guid> avecEmail = await CreerCompte(_akwa.Id).ExecuterAsync(new CreerCompteApprenantCommande(_paul.Id, " paul@mail.cm ", "Apprenant2026"));

        Assert.Equal("saisie-invalide", sansEmail.Erreur!.Code);
        Assert.True(avecEmail.EstSucces);
        Assert.Equal("paul@mail.cm", Assert.Single(_identite.Comptes).Email);
    }

    [Fact]
    public async Task Un_apprenant_n_a_qu_un_seul_compte()
    {
        await CreerCompte(_akwa.Id).ExecuterAsync(new CreerCompteApprenantCommande(_aicha.Id, null, "Apprenant2026"));

        Resultat<Guid> second = await CreerCompte(_akwa.Id).ExecuterAsync(new CreerCompteApprenantCommande(_aicha.Id, "autre@mail.cm", "Apprenant2026"));

        Assert.Equal("conflit", second.Erreur!.Code);
        Assert.Single(_identite.Comptes);
    }

    [Fact]
    public async Task Un_email_deja_pris_est_refuse()
    {
        _identite.Comptes.Add(new FauxServiceIdentite.Compte(Guid.NewGuid(), "aicha@mail.cm", "MotDePasse1", Roles.Secretaire, _akwa.Id) { CentreId = _centre });

        Resultat<Guid> resultat = await CreerCompte(_akwa.Id).ExecuterAsync(new CreerCompteApprenantCommande(_aicha.Id, null, "Apprenant2026"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Une_secretaire_d_un_autre_site_ne_peut_pas_creer_le_compte()
    {
        Resultat<Guid> resultat = await CreerCompte(_bastos.Id).ExecuterAsync(new CreerCompteApprenantCommande(_aicha.Id, null, "Apprenant2026"));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Empty(_identite.Comptes);
    }

    [Fact]
    public async Task Un_compte_apprenant_ne_change_pas_de_role()
    {
        await CreerCompte(_akwa.Id).ExecuterAsync(new CreerCompteApprenantCommande(_aicha.Id, null, "Apprenant2026"));
        Guid compteId = Assert.Single(_identite.Comptes).Id;

        Resultat<CompteDto> resultat = await new ChangerRoleCompte(_identite, _sites, new FausseUniciteEmail(), new FauxCentreCourant(Guid.NewGuid()), NullLogger<ChangerRoleCompte>.Instance)
            .ExecuterAsync(new ChangerRoleCompteCommande(compteId, Roles.Secretaire, _akwa.Id, Guid.NewGuid()));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(Roles.Apprenant, Assert.Single(_identite.Comptes).Role);
    }
}
