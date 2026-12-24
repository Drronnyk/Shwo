using Shwo.Domain.Journal;

namespace Shwo.Application.Abstractions;

/// <summary>La personne connectée qui agit : le journal d'activité note son nom.</summary>
public interface IAuteurCourant
{
    /// <summary>Null quand personne n'est connecté : le démarrage, ou un lien reçu par e-mail.</summary>
    Guid? Id { get; }

    string? Email { get; }
}

/// <summary>Le journal ne s'écrit pas ici : l'Infrastructure le remplit à chaque enregistrement.</summary>
public interface IJournalDepot
{
    /// <summary>Une page du journal, de l'action la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<EntreeJournal>> ListerAsync(CategorieJournal? categorie, int passer, int prendre, CancellationToken ct);
}
