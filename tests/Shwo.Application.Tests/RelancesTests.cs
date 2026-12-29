using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Application.Relances;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>La relance d'un impayé : un e-mail prérempli, relu par la secrétaire, puis noté sur le dossier.</summary>
public class RelancesTests
{
    private static readonly Guid Akwa = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxCentreDepot _centres = new();
    private readonly FauxEnvoyeurEmail _envoyeur = new();
    private readonly FausseUniteDeTravail _unite = new();
    private readonly Centre _centre = Centre.Creer("BingDeutsch", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    // Le 20 mai 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    public RelancesTests()
    {
        _centres.Centres.Add(_centre);
    }

    private PreparerRelance Preparer(Guid? siteImpose = null) => new(
        _inscriptions, _apprenants, _centres, new FauxCentreCourant(_centre.Id), new FauxPerimetre(siteImpose), _horloge);

    private EnvoyerRelance Envoyer(Guid? siteImpose = null) => new(
        _inscriptions, _apprenants, _centres, new FauxCentreCourant(_centre.Id), new FauxPerimetre(siteImpose), _envoyeur, _unite, FauxForfait.SansLimite(), _horloge);

    private NoterRelanceWhatsApp Noter(Guid? siteImpose = null) => new(
        _inscriptions, _apprenants, new FauxPerimetre(siteImpose), _unite, _horloge);

    /// <summary>Niveau à 25 000 en 4 semaines, frais 10 000 : tout est en retard si le début date du 20 mars.</summary>
    private Inscription Inscrire(string? email = "aicha@exemple.cm", DateOnly? debut = null)
    {
        Apprenant apprenant = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), email, LangueInterface.Francais, Akwa);
        _apprenants.Ajouter(apprenant);
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));
        Inscription inscription = Inscription.Creer(apprenant.Id, Akwa, tarif, Montant.Creer(10_000m), debut ?? new DateOnly(2027, 3, 20), 4);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    [Fact]
    public async Task La_relance_est_preremplie_avec_le_prenom_le_montant_et_le_motif_sans_rien_envoyer()
    {
        Inscription inscription = Inscrire();

        RelanceDto relance = (await Preparer().ExecuterAsync(inscription.Id)).Valeur!;

        Assert.Equal("aicha@exemple.cm", relance.Destinataire);
        Assert.Contains("BingDeutsch", relance.Objet);
        Assert.StartsWith("Bonjour Aïcha,", relance.Message);
        Assert.Contains("35 000 FCFA", relance.Message);
        Assert.Contains("frais d'inscription et solde du niveau", relance.Message);
        Assert.EndsWith("BingDeutsch", relance.Message);
        Assert.DoesNotContain("{", relance.Message);
        Assert.Null(relance.RelanceLe);
        Assert.Empty(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Le_texte_du_centre_remplace_celui_de_Shwo_et_un_mot_inconnu_reste_visible()
    {
        Inscription inscription = Inscrire();
        await new ModifierMessageRelance(_centres, new FauxCentreCourant(_centre.Id), _unite)
            .ExecuterAsync(new ModifierMessageRelanceCommande("{Prenom}, il reste {MONTANT}. {surprise}"));

        Assert.Equal("Aïcha, il reste 35 000 FCFA. {surprise}", (await Preparer().ExecuterAsync(inscription.Id)).Valeur!.Message);
    }

    [Fact]
    public async Task Envoyer_part_au_nom_du_centre_avec_le_message_relu_et_note_la_relance()
    {
        _centre.ModifierInformations("BingDeutsch", null, null, "contact@bingdeutsch.cm", null);
        Inscription inscription = Inscrire();

        Resultat<RelanceEnvoyeeDto> resultat = await Envoyer().ExecuterAsync(
            inscription.Id, new EnvoyerRelanceCommande("Bonjour <b>Aïcha</b>,\nà bientôt."));

        MessageEmail email = Assert.Single(_envoyeur.Envoyes);
        Assert.Equal("aicha@exemple.cm", email.Destinataire);
        Assert.Equal("BingDeutsch", email.NomExpediteur);
        Assert.Equal("contact@bingdeutsch.cm", email.ReponseA);
        Assert.Equal("Bonjour <b>Aïcha</b>,\nà bientôt.", email.Texte);
        Assert.Contains("&lt;b&gt;", email.Html);
        Assert.Contains(",<br>", email.Html);
        Assert.Equal(_horloge.GetUtcNow(), resultat.Valeur!.RelanceLe);
        Assert.Equal(_horloge.GetUtcNow(), inscription.RelanceLe);
        Assert.Equal(1, _unite.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_e_mail_qui_ne_part_pas_ne_note_pas_la_relance()
    {
        Inscription inscription = Inscrire();
        _envoyeur.EnPanne = true;

        Resultat<RelanceEnvoyeeDto> resultat = await Envoyer().ExecuterAsync(inscription.Id, new EnvoyerRelanceCommande("Bonjour"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Null(inscription.RelanceLe);
        Assert.Equal(0, _unite.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_dossier_a_jour_ne_se_relance_pas()
    {
        Inscription aJour = Inscrire(debut: new DateOnly(2027, 5, 18));

        Assert.Equal("conflit", (await Preparer().ExecuterAsync(aJour.Id)).Erreur!.Code);
        Assert.Equal("conflit", (await Envoyer().ExecuterAsync(aJour.Id, new EnvoyerRelanceCommande("Bonjour"))).Erreur!.Code);
        Assert.Equal("conflit", (await Noter().ExecuterAsync(aJour.Id)).Erreur!.Code);
        Assert.Empty(_envoyeur.Envoyes);
        Assert.Null(aJour.RelanceLe);
    }

    [Fact]
    public async Task Sans_e_mail_le_message_est_quand_meme_prepare_pour_WhatsApp_et_la_relance_se_note()
    {
        Inscription inscription = Inscrire(email: null);

        RelanceDto relance = (await Preparer().ExecuterAsync(inscription.Id)).Valeur!;
        Assert.Null(relance.Destinataire);
        Assert.Equal("+237677123456", relance.Telephone);
        Assert.StartsWith("Bonjour Aïcha,", relance.Message);
        Assert.Equal("conflit", (await Envoyer().ExecuterAsync(inscription.Id, new EnvoyerRelanceCommande("Bonjour"))).Erreur!.Code);
        Assert.Null(inscription.RelanceLe);

        Assert.Equal(_horloge.GetUtcNow(), (await Noter().ExecuterAsync(inscription.Id)).Valeur!.RelanceLe);

        Assert.Equal(_horloge.GetUtcNow(), inscription.RelanceLe);
        Assert.Equal(1, _unite.NombreDeSauvegardes);
        Assert.Empty(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Une_secretaire_ne_relance_pas_un_dossier_d_un_autre_site()
    {
        Inscription inscription = Inscrire();
        Guid autreSite = Guid.NewGuid();

        Assert.Equal("introuvable", (await Preparer(autreSite).ExecuterAsync(inscription.Id)).Erreur!.Code);
        Assert.Equal("introuvable", (await Noter(autreSite).ExecuterAsync(inscription.Id)).Erreur!.Code);
        Assert.Equal("introuvable", (await Envoyer(autreSite).ExecuterAsync(inscription.Id, new EnvoyerRelanceCommande("Bonjour"))).Erreur!.Code);
        Assert.Empty(_envoyeur.Envoyes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Un_message_vide_est_refuse(string? message)
    {
        Inscription inscription = Inscrire();

        Assert.Equal("saisie-invalide", (await Envoyer().ExecuterAsync(inscription.Id, new EnvoyerRelanceCommande(message))).Erreur!.Code);
    }
}
