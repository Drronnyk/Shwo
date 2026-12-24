using Shwo.Domain.Common;
using Shwo.Domain.Images;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Documents;

/// <summary>
/// Un document que le centre vend : un manuel, un cahier d'exercices, un dictionnaire…
/// Le directeur le crée et fixe son prix ; chaque site tient son propre stock.
/// </summary>
/// <remarks>
/// La langue et le niveau sont facultatifs : « Menschen A1 » est rattaché à l'allemand A1 et sera proposé
/// en premier à une inscription en allemand A1, un dictionnaire général ne l'est à rien.
/// Un document n'est jamais supprimé : retiré du catalogue, il reste lisible dans l'historique.
/// </remarks>
public sealed class Document : Entite, IAvecPhoto
{
    public const int LongueurMaxTitre = 150;

    /// <summary>Au-delà, c'est sûrement une faute de frappe (un zéro de trop).</summary>
    public const int QuantiteMaxParMouvement = 10_000;

    private readonly List<StockDocument> _stocks = [];
    private readonly List<MouvementStock> _mouvements = [];

    public string Titre { get; private set; }

    public Guid? LangueId { get; private set; }

    /// <summary>Seulement avec une langue : « A1 » tout court ne veut rien dire.</summary>
    public Niveau? Niveau { get; private set; }

    /// <summary>Le prix de vente d'un exemplaire, le même sur tous les sites.</summary>
    public Montant Prix { get; private set; }

    /// <summary>Faux une fois retiré du catalogue : on ne le met plus en stock et on ne le vend plus.</summary>
    public bool Actif { get; private set; }

    public IReadOnlyList<StockDocument> Stocks => _stocks.AsReadOnly();

    public IReadOnlyList<MouvementStock> Mouvements => _mouvements.AsReadOnly();

    /// <inheritdoc />
    public DateTimeOffset? PhotoModifieeLe { get; private set; }

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Document()
    {
        Titre = null!;
        Prix = null!;
    }

    private Document(string titre, Guid? langueId, Niveau? niveau, Montant prix)
    {
        Titre = titre;
        LangueId = langueId;
        Niveau = niveau;
        Prix = prix;
        Actif = true;
    }

    public static Document Creer(string titre, Guid? langueId, Niveau? niveau, Montant prix)
    {
        (string titreValide, Guid? langue, Niveau? niveauValide, Montant prixValide) = Verifier(titre, langueId, niveau, prix);
        return new Document(titreValide, langue, niveauValide, prixValide);
    }

    /// <summary>Corrige la fiche. Le prix change pour les ventes à venir, pas pour celles déjà faites.</summary>
    public void Modifier(string titre, Guid? langueId, Niveau? niveau, Montant prix)
    {
        (Titre, LangueId, Niveau, Prix) = Verifier(titre, langueId, niveau, prix);
    }

    public void Retirer()
    {
        if (!Actif)
        {
            throw new InvalidOperationException("Ce document est déjà retiré du catalogue.");
        }

        Actif = false;
    }

    public void Remettre()
    {
        if (Actif)
        {
            throw new InvalidOperationException("Ce document est déjà au catalogue.");
        }

        Actif = true;
    }

    /// <summary>Le nombre d'exemplaires dans ce site (zéro s'il n'en a jamais reçu).</summary>
    public int QuantiteEnStock(Guid siteId) => _stocks.SingleOrDefault(s => s.SiteId == siteId)?.Quantite ?? 0;

    /// <summary>Des exemplaires reçus dans un site : ils s'ajoutent à son stock, et l'entrée est gardée dans l'historique.</summary>
    public MouvementStock MettreEnStock(Guid siteId, int quantite, DateTimeOffset le)
    {
        Garde.IdObligatoire(siteId, "Le site", nameof(siteId));
        VerifierQuantite(quantite);
        if (!Actif)
        {
            throw new InvalidOperationException("Ce document est retiré du catalogue : remettez-le avant de le mettre en stock.");
        }

        StockDocument stock = StockDu(siteId);
        stock.Ajouter(quantite);

        MouvementStock mouvement = MouvementStock.Creer(siteId, TypeMouvementStock.Entree, quantite, le, stock.Quantite);
        _mouvements.Add(mouvement);
        return mouvement;
    }

    /// <summary>
    /// Une vente : les exemplaires sortent tout de suite du stock du site. Refusée s'il n'en reste pas assez
    /// dans ce site (le stock des autres sites ne compte pas), ou si le document est retiré du catalogue.
    /// </summary>
    public MouvementStock Destocker(Guid siteId, int quantite, Guid venteId, DateTimeOffset le)
    {
        Garde.IdObligatoire(siteId, "Le site", nameof(siteId));
        Garde.IdObligatoire(venteId, "La vente", nameof(venteId));
        VerifierQuantite(quantite);
        if (!Actif)
        {
            throw new InvalidOperationException($"« {Titre} » est retiré du catalogue : il ne se vend plus.");
        }

        StockDocument stock = SortirDuStock(siteId, quantite);

        MouvementStock mouvement = MouvementStock.Creer(siteId, TypeMouvementStock.Vente, quantite, le, stock.Quantite, venteId);
        _mouvements.Add(mouvement);
        return mouvement;
    }

    /// <summary>
    /// Une vente annulée : les exemplaires reviennent dans le stock du site où ils avaient été vendus,
    /// même si le document a été retiré du catalogue entre-temps (ils sont bien sur l'étagère).
    /// </summary>
    public MouvementStock RemettreEnStock(Guid siteId, int quantite, Guid venteId, DateTimeOffset le)
    {
        Garde.IdObligatoire(siteId, "Le site", nameof(siteId));
        Garde.IdObligatoire(venteId, "La vente", nameof(venteId));
        VerifierQuantite(quantite);

        StockDocument stock = StockDu(siteId);
        stock.Ajouter(quantite);

        MouvementStock mouvement = MouvementStock.Creer(siteId, TypeMouvementStock.RetourVente, quantite, le, stock.Quantite, venteId);
        _mouvements.Add(mouvement);
        return mouvement;
    }

    /// <summary>
    /// Un livre compris dans les frais, remis à l'apprenant : un exemplaire sort du stock du site, sans vente.
    /// Permis même si le document est retiré du catalogue : le livre a été promis à l'inscription.
    /// </summary>
    public MouvementStock SortirLivreCompris(Guid siteId, Guid livreComprisId, DateTimeOffset le)
    {
        Garde.IdObligatoire(siteId, "Le site", nameof(siteId));
        Garde.IdObligatoire(livreComprisId, "Le livre compris", nameof(livreComprisId));

        StockDocument stock = SortirDuStock(siteId, 1);
        MouvementStock mouvement = MouvementStock.Creer(
            siteId, TypeMouvementStock.Remise, 1, le, stock.Quantite, livreComprisId: livreComprisId);
        _mouvements.Add(mouvement);
        return mouvement;
    }

    /// <summary>Une remise annulée : l'exemplaire revient dans le stock du site.</summary>
    public MouvementStock ReprendreLivreCompris(Guid siteId, Guid livreComprisId, DateTimeOffset le)
    {
        Garde.IdObligatoire(siteId, "Le site", nameof(siteId));
        Garde.IdObligatoire(livreComprisId, "Le livre compris", nameof(livreComprisId));

        StockDocument stock = StockDu(siteId);
        stock.Ajouter(1);
        MouvementStock mouvement = MouvementStock.Creer(
            siteId, TypeMouvementStock.RetourRemise, 1, le, stock.Quantite, livreComprisId: livreComprisId);
        _mouvements.Add(mouvement);
        return mouvement;
    }

    /// <summary>Retire les exemplaires du stock du site, ou refuse s'il n'en reste pas assez.</summary>
    private StockDocument SortirDuStock(Guid siteId, int quantite)
    {
        int disponible = QuantiteEnStock(siteId);
        if (disponible < quantite)
        {
            throw new InvalidOperationException(disponible == 0
                ? $"Il ne reste plus aucun exemplaire de « {Titre} » dans ce site."
                : $"Il ne reste que {disponible} exemplaire{(disponible > 1 ? "s" : string.Empty)} de « {Titre} » dans ce site.");
        }

        StockDocument stock = StockDu(siteId);
        stock.Retirer(quantite);
        return stock;
    }

    private StockDocument StockDu(Guid siteId)
    {
        StockDocument? stock = _stocks.SingleOrDefault(s => s.SiteId == siteId);
        if (stock is null)
        {
            stock = StockDocument.Ouvrir(siteId);
            _stocks.Add(stock);
        }

        return stock;
    }

    private static void VerifierQuantite(int quantite)
    {
        if (quantite < 1 || quantite > QuantiteMaxParMouvement)
        {
            throw new ArgumentException(
                $"La quantité doit être comprise entre 1 et {QuantiteMaxParMouvement} exemplaires.", nameof(quantite));
        }
    }

    private static (string Titre, Guid? LangueId, Niveau? Niveau, Montant Prix) Verifier(
        string titre, Guid? langueId, Niveau? niveau, Montant prix)
    {
        string titreValide = Garde.TexteObligatoire(titre, "Le titre", LongueurMaxTitre, nameof(titre));
        ArgumentNullException.ThrowIfNull(prix);

        Guid? langue = langueId == Guid.Empty ? null : langueId;
        if (niveau is not null)
        {
            if (!Enum.IsDefined(niveau.Value))
            {
                throw new ArgumentException("Le niveau est inconnu.", nameof(niveau));
            }

            if (langue is null)
            {
                throw new ArgumentException("Un niveau se précise avec une langue : choisissez d'abord la langue.", nameof(niveau));
            }
        }

        if (prix == Montant.Zero)
        {
            throw new ArgumentException("Le prix d'un document doit être strictement positif.", nameof(prix));
        }

        return (titreValide, langue, niveau, prix);
    }

    public void NoterPhoto(DateTimeOffset? modifieeLe) => PhotoModifieeLe = modifieeLe;
}
