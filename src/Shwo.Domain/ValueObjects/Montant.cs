namespace Shwo.Domain.ValueObjects;

/// <summary>
/// Montant en francs CFA (XAF), sans centimes.
/// </summary>
public sealed record Montant : IComparable<Montant>
{
    public static Montant Zero { get; } = new(0m);

    public decimal Valeur { get; }

    private Montant(decimal valeur)
    {
        Valeur = valeur;
    }

    public static Montant Creer(decimal valeur)
    {
        if (valeur < 0)
        {
            throw new ArgumentException("Un montant ne peut pas être négatif.", nameof(valeur));
        }

        if (decimal.Truncate(valeur) != valeur)
        {
            throw new ArgumentException("Un montant en FCFA ne peut pas avoir de centimes.", nameof(valeur));
        }

        return new Montant(valeur);
    }

    public static Montant operator +(Montant gauche, Montant droite)
    {
        ArgumentNullException.ThrowIfNull(gauche);
        ArgumentNullException.ThrowIfNull(droite);

        return new Montant(gauche.Valeur + droite.Valeur);
    }

    public static Montant operator -(Montant gauche, Montant droite)
    {
        ArgumentNullException.ThrowIfNull(gauche);
        ArgumentNullException.ThrowIfNull(droite);

        if (droite.Valeur > gauche.Valeur)
        {
            throw new InvalidOperationException(
                "La soustraction donnerait un montant négatif, ce qui n'est pas autorisé.");
        }

        return new Montant(gauche.Valeur - droite.Valeur);
    }

    public int CompareTo(Montant? autre)
    {
        return autre is null ? 1 : Valeur.CompareTo(autre.Valeur);
    }

    public static bool operator >(Montant gauche, Montant droite) => Comparer<Montant>.Default.Compare(gauche, droite) > 0;

    public static bool operator <(Montant gauche, Montant droite) => Comparer<Montant>.Default.Compare(gauche, droite) < 0;

    public static bool operator >=(Montant gauche, Montant droite) => Comparer<Montant>.Default.Compare(gauche, droite) >= 0;

    public static bool operator <=(Montant gauche, Montant droite) => Comparer<Montant>.Default.Compare(gauche, droite) <= 0;
}
