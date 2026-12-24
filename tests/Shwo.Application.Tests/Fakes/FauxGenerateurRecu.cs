using Shwo.Application.Recus;
using Shwo.Domain.Centres;

namespace Shwo.Application.Tests.Fakes;

/// <summary>Ne dessine rien : retient ce qu'on lui demande d'imprimer.</summary>
public sealed class FauxGenerateurRecu : IGenerateurRecu
{
    public RecuImprimable? Recu { get; private set; }

    public StyleRecu? Style { get; private set; }

    public byte[] Pdf(RecuImprimable recu, StyleRecu style) => Retenir(recu, style, 1);

    public byte[] Image(RecuImprimable recu, StyleRecu style) => Retenir(recu, style, 2);

    private byte[] Retenir(RecuImprimable recu, StyleRecu style, byte contenu)
    {
        Recu = recu;
        Style = style;
        return [contenu];
    }
}
