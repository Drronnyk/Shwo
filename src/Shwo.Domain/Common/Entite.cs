namespace Shwo.Domain.Common;

/// <summary>
/// Classe de base des entités : une entité se définit par son identité (Id), pas par ses valeurs.
/// </summary>
public abstract class Entite : IEquatable<Entite>
{
    public Guid Id { get; private set; }

    protected Entite()
    {
        // Guid version 7 : ordonné dans le temps, donc efficace comme clé d'index en base.
        Id = Guid.CreateVersion7();
    }

    public bool Equals(Entite? autre)
    {
        if (autre is null)
        {
            return false;
        }

        if (ReferenceEquals(this, autre))
        {
            return true;
        }

        return GetType() == autre.GetType() && Id == autre.Id;
    }

    public override bool Equals(object? obj) => obj is Entite autre && Equals(autre);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entite? gauche, Entite? droite) =>
        gauche is null ? droite is null : gauche.Equals(droite);

    public static bool operator !=(Entite? gauche, Entite? droite) => !(gauche == droite);
}
