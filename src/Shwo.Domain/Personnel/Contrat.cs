namespace Shwo.Domain.Personnel;

/// <summary>Le contrat d'un membre du personnel. Seul son type est obligatoire.</summary>
public sealed record Contrat
{
    public TypeContrat Type { get; private init; }

    public DateOnly? Debut { get; private init; }

    /// <summary>Toujours null pour un CDI.</summary>
    public DateOnly? Fin { get; private init; }

    private Contrat()
    {
    }

    public static Contrat Creer(TypeContrat type, DateOnly? debut, DateOnly? fin)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Le type de contrat est obligatoire.", nameof(type));
        }

        if (type == TypeContrat.Cdi && fin is not null)
        {
            throw new ArgumentException("Un CDI n'a pas de date de fin.", nameof(fin));
        }

        if (fin < debut)
        {
            throw new ArgumentException("La fin du contrat ne peut pas précéder son début.", nameof(fin));
        }

        return new Contrat { Type = type, Debut = debut, Fin = fin };
    }
}
