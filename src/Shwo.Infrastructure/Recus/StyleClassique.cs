using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Shwo.Application.Recus;

namespace Shwo.Infrastructure.Recus;

/// <summary>La feuille A5 d'origine : sobre, des filets, peu d'encre.</summary>
internal static class StyleClassique
{
    public static void Composer(PageDescriptor page, RecuImprimable recu)
    {
        page.Size(PageSizes.A5);
        page.Margin(12, Unit.Millimetre);

        page.Content().Column(colonne =>
        {
            colonne.Spacing(16);

            colonne.Item().BorderBottom(1.2f).BorderColor(Encres.Nuit).PaddingBottom(12).Row(rangee =>
            {
                rangee.Spacing(10);
                rangee.AutoItem().Logo(recu.Logo, 42);
                rangee.RelativeItem().Coordonnees(recu.EnTete, 13, Encres.Nuit, Encres.Doux);
                rangee.AutoItem().Column(numero =>
                {
                    numero.Item().AlignRight().Text("Reçu n°").FontSize(8).FontColor(Encres.Doux);
                    numero.Item().AlignRight().Text(recu.Numero).FontSize(12).Bold().FontColor(Encres.Nuit);
                    numero.Item().AlignRight().Text(RecuImprimable.DateLongue(recu.Date)).FontSize(8).FontColor(Encres.Doux);
                });
            });

            colonne.Item().AlignCenter().Text(recu.Titre).FontSize(14).Bold().FontColor(Encres.Nuit);
            colonne.Annulation(recu.Annulation);
            colonne.Item().Lignes(recu.Lignes, 9);

            colonne.Item().BorderTop(0.75f).BorderBottom(0.75f).BorderColor(Encres.Trait).PaddingVertical(12).Row(rangee =>
            {
                rangee.RelativeItem().AlignMiddle().Text("Montant reçu").FontColor(Encres.Doux);
                rangee.AutoItem().Montant(recu, 20, Encres.Nuit);
            });

            if (recu.Solde is not null)
            {
                colonne.Item().Text(recu.Solde);
            }
        });

        page.Footer().Pied(recu.EnTete.Mentions, 48);
    }
}
