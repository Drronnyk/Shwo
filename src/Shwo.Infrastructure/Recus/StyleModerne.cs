using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Shwo.Application.Recus;

namespace Shwo.Infrastructure.Recus;

/// <summary>Une feuille A5 en couleur : un bandeau violet, puis le montant dans un grand encart.</summary>
internal static class StyleModerne
{
    private const float Marge = 12;

    public static void Composer(PageDescriptor page, RecuImprimable recu)
    {
        page.Size(PageSizes.A5);

        page.Header().Background(Encres.Violet).PaddingHorizontal(Marge, Unit.Millimetre).PaddingVertical(9, Unit.Millimetre).Row(rangee =>
        {
            rangee.Spacing(12);
            // Un fond blanc sous le logo : il reste lisible sur le violet, quelle que soit sa couleur.
            rangee.AutoItem().Background(Encres.Blanc).CornerRadius(8).Padding(4).Logo(recu.Logo, 40);
            rangee.RelativeItem().Coordonnees(recu.EnTete, 15, Encres.Blanc, Encres.Lavande);
        });

        page.Content().PaddingHorizontal(Marge, Unit.Millimetre).PaddingTop(16).Column(colonne =>
        {
            colonne.Spacing(16);

            colonne.Item().Row(rangee =>
            {
                rangee.RelativeItem().Column(titre =>
                {
                    titre.Item().Text(recu.Titre).FontSize(17).Bold().FontColor(Encres.Nuit);
                    titre.Item().Text(RecuImprimable.DateLongue(recu.Date)).FontColor(Encres.Doux);
                });
                rangee.AutoItem().AlignMiddle().Background(Encres.Lavande).CornerRadius(10).PaddingHorizontal(10).PaddingVertical(4)
                    .Text(recu.Numero).Bold().FontColor(Encres.Violet);
            });

            colonne.Annulation(recu.Annulation);

            colonne.Item().Background(Encres.Lavande).CornerRadius(10).Padding(16).Column(encart =>
            {
                encart.Item().Text("Montant reçu").FontColor(Encres.Doux);
                encart.Item().Montant(recu, 26, Encres.Violet);
                if (recu.Solde is not null)
                {
                    encart.Item().PaddingTop(4).Text(recu.Solde);
                }
            });

            colonne.Item().Lignes(recu.Lignes, 9);
        });

        page.Footer().PaddingHorizontal(Marge, Unit.Millimetre).PaddingBottom(Marge, Unit.Millimetre).Pied(recu.EnTete.Mentions, 48);
    }
}
