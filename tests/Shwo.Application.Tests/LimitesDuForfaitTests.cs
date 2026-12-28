using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Personnel;
using Shwo.Application.Plateforme;
using Shwo.Application.Relances;
using Shwo.Application.Securite;
using Shwo.Application.Sites;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Plateforme;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>Un forfait à 100 étudiants refuse le 101e. Même règle pour les comptes, les emplacements et les e-mails du mois.</summary>
public class LimitesDuForfaitTests
{
    private static readonly LimitesForfait Essentiel = new(100, 3, 1, 500, 0);

    private readonly FauxSiteDepot _sites = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxServiceIdentite _identite = new();
    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FausseUniteDeTravail _unite = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));
    private readonly Site _akwa = Site.Creer("Akwa", "Douala");

    public LimitesDuForfaitTests() => _sites.Ajouter(_akwa);

    private static void Refuse<T>(Resultat<T> resultat, string quoi)
    {
        Assert.Equal("conflit", resultat.Erreur?.Code);
        Assert.Contains("Limite atteinte", resultat.Erreur!.Message);
        Assert.Contains("forfait Essentiel", resultat.Erreur.Message);
        Assert.Contains(quoi, resultat.Erreur.Message);
    }

    // ---------- Étudiants ----------

    private Task<Resultat<ApprenantEnregistre>> EnregistrerAsync(FauxForfait forfait) =>
        new EnregistrerApprenant(_apprenants, _sites, _unite, FauxPerimetre.Tous, new FausseUniciteEmail(), new FauxCentreCourant(Guid.NewGuid()), forfait.Limites, TimeProvider.System)
            .ExecuterAsync(new EnregistrerApprenantCommande("Ngo", "Lydie", "677000999", null, LangueInterface.Francais, _akwa.Id, Profils.Majeur));

    [Fact]
    public async Task Le_centieme_etudiant_passe_et_le_cent_unieme_est_refuse()
    {
        Assert.True((await EnregistrerAsync(new FauxForfait(Essentiel) { Usage = new(99, 0, 0, 0) })).EstSucces);

        Refuse(await EnregistrerAsync(new FauxForfait(Essentiel) { Usage = new(100, 0, 0, 0) }), "100 étudiants");
        Assert.Single(_apprenants.Apprenants);
    }

    [Fact]
    public async Task Sans_abonnement_ou_sans_limite_rien_n_est_refuse()
    {
        Assert.True((await EnregistrerAsync(new FauxForfait(null) { Usage = new(5000, 0, 0, 0) })).EstSucces);
        Assert.True((await EnregistrerAsync(new FauxForfait(Essentiel with { Etudiants = null }) { Usage = new(5000, 0, 0, 0) })).EstSucces);
    }

    // ---------- Emplacements ----------

    [Fact]
    public async Task Un_site_de_trop_ne_se_cree_pas_et_ne_se_rouvre_pas()
    {
        FauxForfait plein = new(Essentiel) { Usage = new(0, 0, 1, 0) };
        Refuse(await new CreerSite(_sites, _unite, plein.Limites).ExecuterAsync(new CreerSiteCommande("Bonapriso", "Douala")), "1 emplacement.");

        ChangerEtatSite etat = new(_sites, _unite, plein.Limites);
        Assert.True((await etat.RouvrirAsync(_akwa.Id)).EstSucces); // déjà ouvert : rien ne s'ajoute

        _akwa.Fermer();
        Refuse(await etat.RouvrirAsync(_akwa.Id), "1 emplacement.");
        Assert.False(_akwa.Actif);
        Assert.Single(_sites.Sites);
    }

    // ---------- Comptes ----------

    private static FauxForfait ComptesAuComplet() => new(Essentiel) { Usage = new(0, 3, 0, 0) };

    private MembrePersonnel Awa()
    {
        MembrePersonnel awa = MembrePersonnel.Creer(
            "Ndongo", "Awa", Telephone.Creer("677123456"), "awa@shwo.cm", RolePersonnel.Secretaire, _akwa.Id, [], _horloge.GetUtcNow());
        _membres.Ajouter(awa);
        return awa;
    }

    private FauxServiceIdentite.Compte Compte(MembrePersonnel? membre = null, Guid? apprenantId = null)
    {
        FauxServiceIdentite.Compte compte = new(Guid.NewGuid(), "awa@shwo.cm", "MotDePasse1!", Roles.Secretaire, _akwa.Id)
        {
            Actif = false, MembrePersonnelId = membre?.Id, ApprenantId = apprenantId,
        };
        _identite.Comptes.Add(compte);
        return compte;
    }

    [Fact]
    public async Task Un_compte_de_trop_n_est_ni_cree_ni_invite()
    {
        FauxForfait plein = ComptesAuComplet();
        FauxCentreCourant courant = new(plein.Centre.Id);
        Refuse(
            await new CreerUtilisateur(_identite, _sites, new FausseUniciteEmail(), courant, plein.Limites)
                .ExecuterAsync(new CreerUtilisateurCommande("lydie@shwo.cm", "Secretaire2026", Roles.Secretaire, _akwa.Id)),
            "3 comptes utilisateurs");

        FauxEnvoyeurEmail envoyeur = new();
        MembrePersonnel awa = Awa();
        Refuse(
            await new InviterMembrePersonnel(
                    _membres, _identite, _unite, new FausseUniciteEmail(), courant, new FauxCentreDepot(), envoyeur,
                    new FauxLiensFront(), plein.Limites, _horloge)
                .ExecuterAsync(new InviterMembrePersonnelCommande(awa.Id, "autre@shwo.cm")),
            "3 comptes utilisateurs");

        Assert.Empty(_identite.Comptes);
        Assert.Empty(envoyeur.Envoyes);
        Assert.Equal("awa@shwo.cm", awa.Email);
    }

    [Fact]
    public async Task Un_compte_desactive_ne_se_reactive_pas_au_dela_de_la_limite()
    {
        MembrePersonnel awa = Awa();
        awa.Desactiver();
        FauxServiceIdentite.Compte compte = Compte(awa);
        LimitesDuForfait limites = ComptesAuComplet().Limites;

        Refuse(await new ChangerActivationMembrePersonnel(_membres, _unite, _identite, limites).ExecuterAsync(awa.Id, actif: true), "3 comptes");
        Refuse(await Activation(limites).ReactiverAsync(new ActivationCompteCommande(compte.Id, Guid.NewGuid())), "3 comptes");
        Assert.False(awa.Actif);
        Assert.False(compte.Actif);
    }

    [Fact]
    public async Task Une_fiche_sans_compte_et_le_compte_d_un_apprenant_ne_comptent_pas()
    {
        LimitesDuForfait limites = ComptesAuComplet().Limites;
        MembrePersonnel awa = Awa();
        awa.Desactiver();
        FauxServiceIdentite.Compte apprenant = Compte(apprenantId: Guid.NewGuid());

        Assert.True((await Activation(limites).ReactiverAsync(new ActivationCompteCommande(apprenant.Id, Guid.NewGuid()))).EstSucces);
        _identite.Comptes.Clear();
        Assert.True((await new ChangerActivationMembrePersonnel(_membres, _unite, _identite, limites).ExecuterAsync(awa.Id, actif: true)).EstSucces);
    }

    private ChangerActivationCompte Activation(LimitesDuForfait limites) =>
        new(_identite, limites, NullLogger<ChangerActivationCompte>.Instance);

    // ---------- E-mails ----------

    [Fact]
    public async Task Une_relance_est_comptee_puis_refusee_une_fois_le_mois_epuise()
    {
        FauxInscriptionDepot inscriptions = new();
        FauxCentreDepot centres = new();
        FauxEnvoyeurEmail envoyeur = new();
        Apprenant aicha = Apprenant.Creer(
            "Mbarga", "Aïcha", Telephone.Creer("677123456"), "aicha@exemple.cm", LangueInterface.Francais, _akwa.Id);
        _apprenants.Ajouter(aicha);
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));
        Inscription inscription = Inscription.Creer(aicha.Id, _akwa.Id, tarif, Montant.Creer(10_000m), new DateOnly(2027, 3, 20), 4);
        inscriptions.Ajouter(inscription);

        async Task<Resultat<RelanceEnvoyeeDto>> Relancer(FauxForfait forfait)
        {
            centres.Centres.Add(forfait.Centre);
            return await new EnvoyerRelance(
                    inscriptions, _apprenants, centres, new FauxCentreCourant(forfait.Centre.Id), FauxPerimetre.Tous, envoyeur, _unite,
                    forfait.Limites, _horloge)
                .ExecuterAsync(inscription.Id, new EnvoyerRelanceCommande("Bonjour"));
        }

        FauxForfait ouvert = new(Essentiel) { Usage = new(0, 0, 0, 499) };
        Assert.True((await Relancer(ouvert)).EstSucces);
        Assert.Equal(1, ouvert.Centre.EmailsEnvoyesEn(new DateOnly(2027, 5, 31)));

        Refuse(await Relancer(new FauxForfait(Essentiel) { Usage = new(0, 0, 0, 500) }), "500 e-mails par mois");
        Assert.Contains("ne comprend pas", (await Relancer(new FauxForfait(Essentiel with { EmailsParMois = 0 }))).Erreur!.Message);
        Assert.Single(envoyeur.Envoyes);
    }

    // ---------- Où en est le forfait ----------

    [Fact]
    public async Task L_alerte_vient_a_80_pour_cent_des_etudiants_et_des_e_mails_seulement()
    {
        Assert.Equal(
            [
                new UsageForfaitDto(RessourceForfait.Etudiants, 80, 100, true),
                new UsageForfaitDto(RessourceForfait.Comptes, 3, 3, false),
                new UsageForfaitDto(RessourceForfait.Emplacements, 1, 1, false),
                new UsageForfaitDto(RessourceForfait.EmailsParMois, 399, 500, false),
            ],
            await new FauxForfait(Essentiel) { Usage = new(80, 3, 1, 399) }.Limites.UsageAsync());

        // E-mails non compris, étudiants sans limite : rien à surveiller.
        Assert.DoesNotContain(
            await new FauxForfait(new LimitesForfait(null, 3, 1, 0, 0)) { Usage = new(900, 0, 0, 0) }.Limites.UsageAsync(), u => u.Alerte);
        Assert.Empty(await new FauxForfait(null).Limites.UsageAsync());
    }
}
