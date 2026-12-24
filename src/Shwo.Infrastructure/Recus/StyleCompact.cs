using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shwo.Application.Recus;

namespace Shwo.Infrastructure.Recus;

/// <summary>
/// Un ticket de la largeur d'une feuille A5, dont la hauteur suit le contenu : deux ou trois tiennent sur une feuille A4.
/// </summary>
internal static class StyleCompact
{
    public static void Composer(PageDescriptor page, RecuImprimable recu)
    {
        page.ContinuousSize(148, Unit.Millimetre);
        page.Margin(8, Unit.Millimetre);

        page.Content().Column(colonne =>
        {
            colonne.Spacing(9);

            colonne.Item().Row(rangee =>
            {
                rangee.Spacing(8);
                rangee.AutoItem().Logo(recu.Logo, 30);
                rangee.RelativeItem().Coordonnees(recu.EnTete, 11, Encres.Nuit, Encres.Doux);
                rangee.AutoItem().Column(numero =>
                {
                    numero.Item().AlignRight().Text($"{recu.Titre} {recu.Numero}").Bold().FontColor(Encres.Nuit);
                    numero.Item().AlignRight().Text(RecuImprimable.DateLongue(recu.Date)).FontSize(8).FontColor(Encres.Doux);
                });
            });

            colonne.Annulation(recu.Annulation);

            colonne.Item().BorderTop(0.75f).BorderBottom(0.75f).BorderColor(Encres.Trait).PaddingVertical(8).Row(rangee =>
            {
                rangee.Spacing(14);
                rangee.RelativeItem().Lignes(recu.Lignes, 4);
                rangee.ConstantItem(125).AlignMiddle().Column(montant =>
                {
                    montant.Item().AlignRight().Montant(recu, 16, Encres.Nuit);
                    if (recu.Solde is not null)
                    {
                        montant.Item().AlignRight().Text(recu.Solde).FontSize(8).FontColor(Encres.Doux).AlignRight();
                    }
                });
            });

            colonne.Item().Pied(recu.EnTete.Mentions, 26);
        });
    }
}
