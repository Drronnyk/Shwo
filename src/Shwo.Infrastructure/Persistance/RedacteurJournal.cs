using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Shwo.Application.Abstractions;
using Shwo.Application.Inscriptions;
using Shwo.Application.Securite;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Calendrier;
using Shwo.Domain.Centres;
using Shwo.Domain.Documents;
using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Journal;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;
using Shwo.Domain.Ventes;
using Shwo.Infrastructure.Identite;
using Shwo.Infrastructure.Persistance.Configurations;

namespace Shwo.Infrastructure.Persistance;

/// <summary>
/// Écrit le journal d'activité. Juste avant chaque enregistrement, il lit ce qui va changer en base et rédige
/// une phrase pour ce qui touche à l'argent, aux réglages et aux accès. Le reste (apprenants, sessions…) n'est pas noté.
/// </summary>
/// <remarks>
/// Un seul endroit plutôt qu'un appel dans chaque cas d'usage : un nouvel écran qui encaisse ne peut pas l'oublier.
/// Les lignes partent dans la même transaction que l'action : l'une n'existe jamais sans l'autre.
/// </remarks>
internal sealed class RedacteurJournal(ShwoDbContext db, IAuteurCourant? auteur, DateTimeOffset maintenant, HashSet<Guid> comptesCrees)
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Les réglages du centre, dans les mots de l'écran Paramètres.</summary>
    private static readonly Dictionary<string, string> ReglagesDuCentre = new()
    {
        [nameof(Centre.Nom)] = "nom",
        [nameof(Centre.Adresse)] = "adresse",
        [nameof(Centre.Telephone)] = "téléphone",
        [nameof(Centre.Email)] = "e-mail",
        [nameof(Centre.LogoModifieLe)] = "logo",
        [nameof(Centre.NumeroAgrement)] = "numéro d'agrément",
        [nameof(Centre.NumeroContribuable)] = "numéro de contribuable",
        [nameof(Centre.MentionsRecu)] = "mentions des reçus",
        [nameof(Centre.StyleRecu)] = "style des reçus",
        [nameof(Centre.ModesPaiement)] = "moyens de paiement",
        [nameof(Centre.MessageRelance)] = "message de relance",
    };

    private readonly List<(Guid CentreId, EntreeJournal Entree)> _lignes = [];

    public async Task<IReadOnlyList<(Guid CentreId, EntreeJournal Entree)>> RedigerAsync(CancellationToken ct)
    {
        // Une copie : chercher un nom peut charger d'autres entités pendant le parcours.
        List<EntityEntry> changements = db.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (EntityEntry e in changements)
        {
            switch (e.Entity)
            {
                case Paiement p:
                    await PaiementAsync(e, p, ct);
                    break;
                case VenteDocument v:
                    await VenteAsync(e, v, ct);
                    break;
                case LivreCompris l when Change(e, nameof(LivreCompris.RemisLe)):
                    // Un livre qui sort sans argent se surveille comme une vente.
                    Noter(
                        e, CategorieJournal.Argent,
                        $"Livre « {l.Titre} » compris dans les frais : {(l.RemisLe is null ? "remise annulée pour" : "remis à")} {await NomPayeurAsync(e, ct)}");
                    break;
                case Inscription i when e.State == EntityState.Modified && Change(e, nameof(Inscription.RelanceLe)):
                    Noter(e, CategorieJournal.Argent, $"Relance envoyée à {await NomApprenantAsync(i.ApprenantId, ct)}");
                    break;
                case Inscription i when e.State == EntityState.Added && i.AvanceRecue > Montant.Zero:
                    Noter(
                        e, CategorieJournal.Argent,
                        $"Avance de {Fcfa(i.AvanceRecue)} reportée sur le niveau {i.Niveau} de {await NomApprenantAsync(i.ApprenantId, ct)}");
                    break;
                case Inscription i when Change(e, nameof(Inscription.AnnuleeLe)):
                    // Ce qui était dû disparaît : cela se surveille comme un paiement annulé.
                    string? langue = (await db.Langues.FindAsync([i.LangueId], ct))?.Nom;
                    Noter(
                        e, CategorieJournal.Argent,
                        $"Inscription de {await NomApprenantAsync(i.ApprenantId, ct)} annulée : {i.Examen ?? $"{langue} {i.Niveau}"}. Motif : {i.MotifAnnulation}");
                    break;
                case Tarif t when PrixChange(e, nameof(Tarif.Prix)):
                    string cours = $"{(await db.Langues.FindAsync([t.LangueId], ct))?.Nom} {t.Niveau}";
                    Prix(e, nameof(Tarif.Prix), $"Prix du cours {cours}, site {await NomSiteAsync(t.SiteId, ct)}");
                    break;
                case Langue l when PrixChange(e, nameof(Langue.FraisInscription)):
                    Prix(e, nameof(Langue.FraisInscription), $"Frais d'inscription, {l.Nom}");
                    break;
                case Document d when PrixChange(e, nameof(Document.Prix)):
                    Prix(e, nameof(Document.Prix), $"Prix du document « {d.Titre} »");
                    break;
                case Session s when PrixChange(e, nameof(Session.Prix)):
                    string? examen = s.ExamenId is Guid id ? (await db.Examens.FindAsync([id], ct))?.Nom : null;
                    Prix(e, nameof(Session.Prix), $"Prix de la préparation {examen}, site {await NomSiteAsync(s.SiteId, ct)}");
                    break;
                case Centre c when e.State == EntityState.Modified:
                    ReglagesCentre(e, c);
                    break;
                // Un centre qu'on ouvre n'est pas noté : seuls les changements d'abonnement le sont.
                case Abonnement a when e.State == EntityState.Added && !EstNouveau(e):
                    string? forfait = (await db.Forfaits.FindAsync([a.ForfaitId], ct))?.Nom;
                    Noter(e, CategorieJournal.Reglages, $"Abonnement {forfait}, du {Date(a.Debut)} au {Date(a.Fin)}");
                    break;
                case Creneau c:
                    Noter(e, CategorieJournal.Reglages, $"Créneau « {c.Nom} » {Verbe(e, nameof(Creneau.Actif), c.Actif)}");
                    break;
                case Utilisateur u:
                    await CompteAsync(e, u, ct);
                    break;
                case IdentityUserRole<Guid> r when e.State == EntityState.Added:
                    await RoleAsync(r, ct);
                    break;
            }
        }

        Calendrier(changements.Where(e => e.Entity is JourFerme).ToList());
        return _lignes;
    }

    private bool EstNouveau(EntityEntry abonnement) =>
        db.Centres.Local.FindEntry((Guid)abonnement.Property(ShwoDbContext.ColonneCentre).CurrentValue!)?.State == EntityState.Added;

    private async Task PaiementAsync(EntityEntry e, Paiement p, CancellationToken ct)
    {
        string quoi = $"Paiement {ObtenirRecu.FormaterNumero(p.NumeroRecu)}";
        if (e.State == EntityState.Added)
        {
            Noter(e, CategorieJournal.Argent, $"{quoi} : {Fcfa(p.Montant)} de {await NomPayeurAsync(e, ct)}, {Mode(p.Mode)}");
        }
        else if (Change(e, nameof(Paiement.EstAnnule)))
        {
            Noter(e, CategorieJournal.Argent, $"{quoi} annulé : {Fcfa(p.Montant)} de {await NomPayeurAsync(e, ct)}. Motif : {p.MotifAnnulation}");
        }
    }

    private async Task VenteAsync(EntityEntry e, VenteDocument v, CancellationToken ct)
    {
        string quoi = $"Vente {ObtenirRecu.FormaterNumero(v.NumeroRecu)}";
        string detail = $"{v.Quantite} × « {v.Titre} »";
        if (e.State == EntityState.Added)
        {
            Noter(e, CategorieJournal.Argent, $"{quoi} : {detail} à {await NomPayeurAsync(e, ct)}, {Fcfa(v.Montant)}, {Mode(v.Mode)}");
        }
        else if (Change(e, nameof(VenteDocument.EstAnnulee)))
        {
            Noter(
                e, CategorieJournal.Argent,
                $"{quoi} annulée : {detail} à {await NomPayeurAsync(e, ct)}, {Fcfa(v.Montant)}. Motif : {v.MotifAnnulation}");
        }
    }

    private void ReglagesCentre(EntityEntry e, Centre centre)
    {
        if (Change(e, nameof(Centre.Actif)))
        {
            Noter(centre.Id, CategorieJournal.Acces, centre.Actif ? "Centre réactivé" : "Centre suspendu");
        }

        List<string> changes = ReglagesDuCentre.Where(r => e.Property(r.Key).IsModified).Select(r => r.Value).ToList();
        if (changes.Count > 0)
        {
            Noter(centre.Id, CategorieJournal.Reglages, $"Paramètres modifiés : {string.Join(", ", changes)}");
        }
    }

    /// <summary>Les jours fériés s'ajoutent par huit d'un clic : une seule ligne les résume.</summary>
    private void Calendrier(List<EntityEntry> jours)
    {
        List<EntityEntry> ajoutes = jours.Where(e => e.State == EntityState.Added).ToList();
        if (ajoutes.Count > 1)
        {
            int annee = ajoutes.Min(e => ((JourFerme)e.Entity).Debut.Year);
            Noter(ajoutes[0], CategorieJournal.Reglages, $"Calendrier : {ajoutes.Count} jours fériés de {annee} ajoutés");
            jours = jours.Except(ajoutes).ToList();
        }

        foreach (EntityEntry e in jours)
        {
            JourFerme j = (JourFerme)e.Entity;
            string dates = j.Debut == j.Fin ? $"le {Date(j.Debut)}" : $"du {Date(j.Debut)} au {Date(j.Fin)}";
            Noter(e, CategorieJournal.Reglages, $"Calendrier : « {j.Nom} », {dates}, {Verbe(e)}");
        }
    }

    private async Task CompteAsync(EntityEntry e, Utilisateur u, CancellationToken ct)
    {
        if (e.State == EntityState.Added)
        {
            comptesCrees.Add(u.Id); // noté avec son rôle, enregistré juste après
            return;
        }

        if (Change(e, nameof(Utilisateur.Actif)))
        {
            Acces(u, $"Compte de {u.Email} {(u.Actif ? "réactivé" : "désactivé")}");
        }

        if (Change(e, nameof(Utilisateur.Email)))
        {
            Acces(u, $"Adresse de {e.Property(nameof(Utilisateur.Email)).OriginalValue} remplacée par {u.Email}");
        }

        if (Change(e, nameof(Utilisateur.SiteId)))
        {
            Acces(u, $"Site de {u.Email} : {(u.SiteId is Guid site ? await NomSiteAsync(site, ct) : "tous")}");
        }

        if (Change(e, nameof(Utilisateur.InvitationEmpreinte)) && u.InvitationEmpreinte is not null)
        {
            Acces(u, $"Invitation envoyée à {u.Email}");
        }

        // Avec le tampon de sécurité : à la connexion, Identity peut rafraîchir le hachage sans que le mot de passe change.
        if (Change(e, nameof(Utilisateur.PasswordHash)) && Change(e, nameof(Utilisateur.SecurityStamp)))
        {
            Acces(u, e.Property(nameof(Utilisateur.PasswordHash)).OriginalValue is null && auteur?.Id is null
                ? $"Invitation acceptée par {u.Email}"
                : auteur?.Id is Guid id && id != u.Id
                    ? $"Mot de passe de {u.Email} réinitialisé"
                    : auteur?.Id is null ? $"Mot de passe de {u.Email} changé par le lien reçu par e-mail" : $"Mot de passe de {u.Email} changé");
        }
    }

    private async Task RoleAsync(IdentityUserRole<Guid> attribution, CancellationToken ct)
    {
        Utilisateur? compte = await db.Users.FindAsync([attribution.UserId], ct);
        string? role = (await db.Roles.FindAsync([attribution.RoleId], ct))?.Name;
        if (compte is null || role is null)
        {
            return;
        }

        string libelle = role == Roles.Secretaire ? "secrétaire" : role.ToLowerInvariant();
        Acces(compte, comptesCrees.Remove(compte.Id) ? $"Compte de {compte.Email} créé, {libelle}" : $"Rôle de {compte.Email} : {libelle}");
    }

    /// <summary>Sans personne connectée (invitation acceptée, lien reçu par e-mail), c'est le titulaire du compte qui agit.</summary>
    private void Acces(Utilisateur compte, string texte) =>
        _lignes.Add((compte.CentreId, EntreeJournal.Creer(maintenant, CategorieJournal.Acces, auteur?.Email ?? compte.Email!, texte)));

    private void Prix(EntityEntry e, string propriete, string quoi)
    {
        Montant? avant = e.State == EntityState.Added ? null : (Montant?)e.Property(propriete).OriginalValue;
        Montant? apres = (Montant?)e.Property(propriete).CurrentValue;
        string nouveau = apres is null ? "à fixer" : Fcfa(apres);
        Noter(e, CategorieJournal.Argent, avant is null ? $"{quoi} : {nouveau}" : $"{quoi} : {nouveau} au lieu de {Fcfa(avant)}");
    }

    private void Noter(EntityEntry e, CategorieJournal categorie, string texte) =>
        Noter((Guid)e.Property(ShwoDbContext.ColonneCentre).CurrentValue!, categorie, texte);

    private void Noter(Guid centreId, CategorieJournal categorie, string texte) =>
        _lignes.Add((centreId, EntreeJournal.Creer(maintenant, categorie, auteur?.Email ?? "Shwo", texte)));

    private static bool PrixChange(EntityEntry e, string propriete) =>
        e.State == EntityState.Added ? e.Property(propriete).CurrentValue is Montant { Valeur: > 0 } : Change(e, propriete);

    /// <summary>La valeur a vraiment changé : Identity marque toutes les colonnes d'un compte comme modifiées.</summary>
    private static bool Change(EntityEntry e, string propriete)
    {
        PropertyEntry p = e.Property(propriete);
        return e.State == EntityState.Modified && p.IsModified && !Equals(p.OriginalValue, p.CurrentValue);
    }

    /// <param name="propriete">La propriété qui dit si l'élément est encore proposé.</param>
    private static string Verbe(EntityEntry e, string? propriete = null, bool actif = true) => e.State switch
    {
        EntityState.Added => "ajouté",
        EntityState.Deleted => "supprimé",
        _ when propriete is not null && Change(e, propriete) => actif ? "remis" : "retiré",
        _ => "modifié",
    };

    private async Task<string> NomPayeurAsync(EntityEntry e, CancellationToken ct)
    {
        if (e.Entity is VenteDocument && e.Property(VenteComptoirConfiguration.CleVente).CurrentValue is Guid venteId)
        {
            VenteComptoir? vente = await db.VentesComptoir.FindAsync([venteId], ct);
            return vente is null ? "un client" : await NomApprenantAsync(vente.ApprenantId, ct);
        }

        Inscription? inscription = await db.Inscriptions.FindAsync([e.Property("InscriptionId").CurrentValue!], ct);
        return inscription is null ? "un apprenant" : await NomApprenantAsync(inscription.ApprenantId, ct);
    }

    private async Task<string> NomApprenantAsync(Guid id, CancellationToken ct) =>
        await db.Apprenants.FindAsync([id], ct) is Apprenant a ? $"{a.Prenom} {a.Nom}" : "un apprenant";

    private async Task<string> NomSiteAsync(Guid id, CancellationToken ct) => (await db.Sites.FindAsync([id], ct))?.Nom ?? "inconnu";

    private static string Date(DateOnly date) => date.ToString("d MMMM yyyy", Francais);

    /// <summary>Avec des espaces insécables : sur un téléphone, « 80 000 FCFA » ne se coupe pas en fin de ligne.</summary>
    private static string Fcfa(Montant montant) =>
        montant.Valeur.ToString("#,0", Francais).Replace('\u202f', '\u00a0') + "\u00a0FCFA";

    private static string Mode(ModePaiement mode) => mode switch
    {
        ModePaiement.Especes => "espèces",
        ModePaiement.OrangeMoney => "Orange Money",
        ModePaiement.MtnMobileMoney => "MTN Mobile Money",
        ModePaiement.VirementBancaire => "virement bancaire",
        _ => mode.ToString(),
    };
}
