using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests.Fakes;

/// <summary>Des profils prêts à l'emploi, pour les tests dont ce n'est pas le sujet.</summary>
internal static class Profils
{
    public static readonly ProfilApprenantDto Majeur = new(
        new PieceIdentiteDto(TypePiece.Cni, "123456789"), new EtatCivilDto(new DateOnly(1998, 4, 12)));

    public static readonly ResponsableDto Mere = new("Rose Mbarga", Filiation.Mere, "699 88 77 66");
}
