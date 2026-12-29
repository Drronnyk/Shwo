using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shwo.Application.Apprenants;
using Shwo.Application.Encaissements;
using Shwo.Application.Impayes;
using Shwo.Application.Inscriptions;
using Shwo.Application.Personnel;
using Shwo.Application.Plateforme;
using Shwo.Application.Referentiel;
using Shwo.Application.Securite;
using Shwo.Application.Sites;
using Shwo.Application.TableauDeBord;

namespace Shwo.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Enregistre les cas d'usage. Appelée une seule fois, dans Program.cs de l'API.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<Centres.ObtenirCentre>();
        services.AddScoped<Centres.ModifierCentre>();
        services.AddScoped<Centres.ModifierMentionsLegales>();
        services.AddScoped<Centres.ModifierMessageRelance>();
        services.AddScoped<Centres.ChoisirStyleRecu>();
        services.AddScoped<Recus.ImprimerRecu>();
        services.AddScoped<Recus.ImprimerRecuVente>();
        services.AddScoped<Recus.ImprimerRecuVenteComptoir>();
        services.AddScoped<Recus.ApercuRecu>();
        services.AddScoped<Centres.ChoisirModesPaiement>();
        services.AddScoped<Centres.DefinirLogoCentre>();
        services.AddScoped<Centres.RetirerLogoCentre>();
        services.AddScoped<Centres.ObtenirLogoCentre>();
        services.AddScoped<CreerSite>();
        services.AddScoped<ListerSites>();
        services.AddScoped<ModifierSite>();
        services.AddScoped<CreerLangue>();
        services.AddScoped<ListerLangues>();
        services.AddScoped<ModifierLangue>();
        services.AddScoped<DefinirNiveauxLangue>();
        services.AddScoped<ChangerOuvertureLangue>();
        services.AddScoped<ApercuLangues>();
        services.AddScoped<StatistiquesLangue>();
        services.AddScoped<ListerEnseignantsLangue>();
        services.AddScoped<DefinirNiveauxEnseignant>();
        services.AddScoped<DefinirGrilleTarifs>();
        services.AddScoped<CreerTarif>();
        services.AddScoped<ListerTarifs>();
        services.AddScoped<ModifierTarif>();
        services.AddScoped<EnregistrerApprenant>();
        services.AddScoped<ObtenirApprenant>();
        services.AddScoped<ModifierApprenant>();
        services.AddScoped<ArchiverApprenant>();
        services.AddScoped<RemettreApprenant>();
        services.AddScoped<RechercherApprenants>();
        services.AddScoped<ListerApprenants>();
        services.AddScoped<ListerInscriptionsApprenant>();
        services.AddScoped<CreerCompteApprenant>();
        services.AddScoped<ListerImpayes>();
        services.AddScoped<Relances.PreparerRelance>();
        services.AddScoped<Relances.EnvoyerRelance>();
        services.AddScoped<Relances.NoterRelanceWhatsApp>();
        services.AddScoped<Centres.EtapesDeDemarrage>();
        services.AddScoped<ListerEncaissements>();
        services.AddScoped<ListerAEncaisser>();
        services.AddScoped<ObtenirPointDeCaisse>();
        services.AddScoped<PasserAuNiveauSuivant>();
        services.AddScoped<ListerInscriptions>();
        services.AddScoped<InscrireApprenant>();
        services.AddScoped<EnregistrerPaiement>();
        services.AddScoped<ObtenirInscription>();
        services.AddScoped<AnnulerPaiement>();
        services.AddScoped<ObtenirRecu>();
        services.AddScoped<VendreDocument>();
        services.AddScoped<AnnulerVenteDocument>();
        services.AddScoped<RemettreLivreCompris>();
        services.AddScoped<AnnulerRemiseLivre>();
        services.AddScoped<Documents.CompterSortiesDocument>();
        services.AddScoped<ObtenirRecuVente>();
        services.AddScoped<SeConnecter>();
        services.AddScoped<SeConnecterAvecGoogle>();
        services.AddScoped<CreerUtilisateur>();
        services.AddScoped<ChangerEtatSite>();
        services.AddScoped<LocaliserSite>();
        services.AddScoped<ApercuSites>();
        services.AddScoped<DemanderDemo>();
        services.AddScoped<ListerCentres>();
        services.AddScoped<CreerCentre>();
        services.AddScoped<ChangerEtatCentre>();
        services.AddScoped<DefinirAbonnement>();
        services.AddScoped<ObtenirAbonnement>();
        services.AddScoped<VerifierAbonnement>();
        services.AddSingleton<SignalAcces>();
        services.AddScoped<RappelerAbonnements>();
        services.AddScoped<LimitesDuForfait>();
        services.AddScoped<EmettreFactures>();
        services.AddScoped<ListerFactures>();
        services.AddScoped<ReglerFacture>();
        services.AddScoped<ImprimerFacture>();
        services.AddScoped<ReglerEmetteur>();
        services.AddScoped<ListerForfaits>();
        services.AddScoped<CreerForfait>();
        services.AddScoped<ModifierForfait>();
        services.AddScoped<SupprimerForfait>();
        services.AddScoped<OrdonnerForfaits>();
        services.AddScoped<ListerUtilisateurs>();
        services.AddScoped<ChangerActivationCompte>();
        services.AddScoped<ChangerRoleCompte>();
        services.AddScoped<ReinitialiserMotDePasse>();
        services.AddScoped<ChangerMonMotDePasse>();
        services.AddScoped<ChangerMonNom>();
        services.AddScoped<ChangerStatutInscription>();
        services.AddScoped<AnnulerInscription>();
        services.AddScoped<ObtenirTableauDeBord>();
        services.AddScoped<EnregistrerMembrePersonnel>();
        services.AddScoped<ObtenirMembrePersonnel>();
        services.AddScoped<ModifierMembrePersonnel>();
        services.AddScoped<ChangerPosteMembrePersonnel>();
        services.AddScoped<ChangerActivationMembrePersonnel>();
        services.AddScoped<ListerPersonnel>();
        services.AddScoped<ObtenirCompteMembre>();
        services.AddScoped<InviterMembrePersonnel>();
        services.AddScoped<VerifierInvitation>();
        services.AddScoped<InviterDirecteur>();
        services.AddScoped<AccepterInvitation>();
        services.AddScoped<DemanderReinitialisation>();
        services.AddScoped<VerifierReinitialisation>();
        services.AddScoped<ReinitialiserParLien>();

        // L'onglet Documents : le catalogue et le stock des sites.
        services.AddScoped<Documents.CreerDocument>();
        services.AddScoped<Documents.ModifierDocument>();
        services.AddScoped<Documents.ChangerCatalogueDocument>();
        services.AddScoped<Documents.ListerDocuments>();
        services.AddScoped<Documents.MettreDocumentEnStock>();
        services.AddScoped<Documents.ListerMouvementsStock>();

        // La vente au comptoir : à un apprenant ou à un client, sans inscription.
        services.AddScoped<Ventes.RechercherAcheteurs>();
        services.AddScoped<Ventes.EnregistrerClient>();
        services.AddScoped<Ventes.VendreAuComptoir>();
        services.AddScoped<Ventes.AnnulerVenteComptoir>();
        services.AddScoped<Ventes.ObtenirRecuVenteComptoir>();

        // Les sessions, leurs créneaux et le catalogue des examens.
        services.AddScoped<Sessions.DescriptionSessions>();
        services.AddScoped<Sessions.ReglageSession>();
        services.AddScoped<Sessions.CreerSession>();
        services.AddScoped<Sessions.ModifierSession>();
        services.AddScoped<Sessions.SupprimerSession>();
        services.AddScoped<Sessions.ChangerInscriptionsSession>();
        services.AddScoped<Sessions.ListerSessions>();
        services.AddScoped<Sessions.ObtenirSession>();
        services.AddScoped<Sessions.CreerCreneau>();
        services.AddScoped<Sessions.ModifierCreneau>();
        services.AddScoped<Sessions.ChangerEtatCreneau>();
        services.AddScoped<Sessions.ListerCreneaux>();
        services.AddScoped<Journal.ListerJournal>();
        services.AddScoped<Calendrier.ListerJoursFermes>();
        services.AddScoped<Calendrier.CreerJourFerme>();
        services.AddScoped<Calendrier.ModifierJourFerme>();
        services.AddScoped<Calendrier.SupprimerJourFerme>();
        services.AddScoped<Calendrier.AjouterJoursFeries>();
        services.AddScoped<Examens.CreerExamen>();
        services.AddScoped<Examens.ModifierExamen>();
        services.AddScoped<Examens.ChangerCatalogueExamen>();
        services.AddScoped<Examens.ListerExamens>();
        services.AddScoped<ChangerDeCreneau>();

        // Les photos des fiches : apprenants, personnel, examens, documents.
        services.AddScoped<Images.FichesAvecPhoto>();
        services.AddScoped<Images.DefinirPhoto>();
        services.AddScoped<Images.RetirerPhoto>();
        services.AddScoped<Images.ObtenirPhoto>();

        return services;
    }
}
