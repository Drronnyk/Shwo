using Shwo.Domain.Referentiel;

namespace Shwo.Domain.Personnel;

/// <summary>Un niveau qu'un enseignant prend dans une langue (ex. l'anglais, en B1).</summary>
public sealed class NiveauEnseigne
{
    public Guid LangueId { get; private set; }

    public Niveau Niveau { get; private set; }

    internal NiveauEnseigne(Guid langueId, Niveau niveau)
    {
        LangueId = langueId;
        Niveau = niveau;
    }
}
