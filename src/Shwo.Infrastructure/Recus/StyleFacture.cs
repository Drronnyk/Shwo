using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Shwo.Application.Recus;

namespace Shwo.Infrastructure.Recus;

/// <summary>Les tailles d'une feuille. L'A5 n'est pas un A4 réduit : son texte resterait trop petit pour être lu.</summary>
/// <remarks>Les textes sont en points, le reste en millimètres.</remarks>
internal sealed record MesuresFacture(
    PageSize Page, float Marge, float LogoCentre, float LogoShwo, float Bandeau, float Espace, float Ligne, float Cachet, float ColonneLibelle,
    float Texte, float Petit, float Nom, float Titre, float Total)
{
    public static readonly MesuresFacture A4 = new(PageSizes.A4, 18, 32, 9, 7, 9, 4, 30, 42, 11.5f, 9.5f, 20, 25, 17);
    public static readonly MesuresFacture A5 = new(PageSizes.A5, 12, 22, 6.6f, 4.5f, 5.5f, 2.6f, 20, 32, 9.2f, 7.8f, 14.5f, 18, 13.5f);
}

/// <summary>
/// La facture : le centre et Shwo en tête, l'apprenant et le règlement, une ligne par article, le total en chiffres
/// puis en lettres, la place du cachet. Des filets horizontaux seulement, pas de tableau fermé.
/// </summary>
internal static class StyleFacture
{
    public const string Titre = "Facture";

    private const string Remerciement = "Merci de votre confiance. Conservez cette facture : elle est nécessaire à toute réclamation.";

    private static readonly string LogoShwo = LireLogoShwo();

    public static void Composer(PageDescriptor page, RecuImprimable recu, MesuresFacture m)
    {
        page.Size(m.Page);
        page.DefaultTextStyle(texte => texte.FontFamily("Lato").FontSize(m.Texte).FontColor(Encres.Texte));

        page.Header().Column(colonne =>
        {
            colonne.Item().PaddingHorizontal(m.Marge, Unit.Millimetre).PaddingVertical(m.Marge * 0.6f, Unit.Millimetre)
                .Element(c => EnTete(c, recu, m));
            colonne.Item().Height(m.Bandeau, Unit.Millimetre).Background(Encres.Violet);
        });

        // ScaleToFit : une facture chargée (longues mentions, annulation) rétrécit un peu au lieu de déborder sur une seconde feuille.
        page.Content().PaddingHorizontal(m.Marge, Unit.Millimetre).PaddingTop(m.Espace, Unit.Millimetre).ScaleToFit().Column(colonne =>
        {
            colonne.Spacing(m.Espace, Unit.Millimetre);
            colonne.Item().AlignCenter().Text(Titre).FontSize(m.Titre).Bold().FontColor(Encres.Nuit);
            colonne.Annulation(recu.Annulation);
            colonne.Item().Element(c => Informations(c, recu, m));
            colonne.Item().Element(c => Articles(c, recu, m));

            if (recu.Annulation is null)
            {
                colonne.Item().Text($"La présente facture est arrêtée au montant de {MontantEnLettres.Francs(recu.Montant)}.").Italic();
            }
        });

        page.Footer().PaddingHorizontal(m.Marge, Unit.Millimetre).Column(colonne =>
        {
            colonne.Item().PaddingVertical(m.Espace * 0.6f, Unit.Millimetre).Row(rangee =>
            {
                rangee.Spacing(m.Marge, Unit.Millimetre);
                rangee.RelativeItem(5).AlignBottom().Column(message =>
                {
                    message.Spacing(4);
                    message.Item().Text(Remerciement).FontSize(m.Petit).FontColor(Encres.Doux);
                    if (recu.EnTete.Mentions is not null)
                    {
                        message.Item().Text(recu.EnTete.Mentions).FontSize(m.Petit - 1).FontColor(Encres.Doux);
                    }
                });
                // Le libellé en haut : le cachet et la signature se posent dessous.
                rangee.RelativeItem(4).MinHeight(m.Cachet, Unit.Millimetre).AlignCenter().Text("Cachet et signature").Bold().FontColor(Encres.Nuit);
            });
            colonne.Item().BorderTop(0.6f).BorderColor(Encres.Trait).PaddingVertical(m.Ligne * 0.7f, Unit.Millimetre).AlignCenter()
                .Text("Généré par Shwo").FontSize(m.Petit).FontColor(Encres.Doux);
        });
    }

    private static void EnTete(IContainer conteneur, RecuImprimable recu, MesuresFacture m) => conteneur.Row(rangee =>
    {
        rangee.Spacing(m.Marge * 0.3f, Unit.Millimetre);

        // Sans logo importé, le nom du centre suffit : celui de Shwo est déjà à droite.
        if (Elements.LireImage(recu.Logo) is Image logo)
        {
            rangee.ConstantItem(m.LogoCentre, Unit.Millimetre).AlignMiddle().MaxHeight(m.LogoCentre, Unit.Millimetre).Image(logo).FitArea();
        }

        rangee.RelativeItem().AlignMiddle().Column(centre =>
        {
            centre.Item().Text(recu.EnTete.Nom).FontSize(m.Nom).Bold().FontColor(Encres.Nuit);
            string?[] details = [$"Site de {recu.EnTete.Site}", recu.EnTete.Adresse, recu.EnTete.Contacts, recu.EnTete.NumerosOfficiels];
            foreach (string detail in details.OfType<string>())
            {
                centre.Item().Text(detail).FontSize(m.Petit).FontColor(Encres.Doux);
            }
        });

        rangee.AutoItem().AlignMiddle().Height(m.LogoShwo, Unit.Millimetre).Width(m.LogoShwo * 353 / 120, Unit.Millimetre).Svg(LogoShwo);
    });

    private static void Informations(IContainer conteneur, RecuImprimable recu, MesuresFacture m) => conteneur.Column(colonne =>
    {
        colonne.Spacing(m.Ligne * 0.45f, Unit.Millimetre);
        (string Libelle, string? Valeur)[] lignes =
        [
            ("Nom", recu.Apprenant),
            ("Reçu n°", string.Join(", ", recu.Numeros)),
            ("Date", RecuImprimable.DateLongue(recu.Date)),
            ("Mode de paiement", recu.Mode),
            ("Référence", recu.Reference),
        ];
        foreach ((string libelle, string? valeur) in lignes.Where(l => l.Valeur is not null))
        {
            colonne.Item().Row(rangee =>
            {
                rangee.ConstantItem(m.ColonneLibelle, Unit.Millimetre).Text(libelle).Bold().FontColor(Encres.Nuit);
                rangee.RelativeItem().Text(valeur!);
            });
        }
    });

    private static void Articles(IContainer conteneur, RecuImprimable recu, MesuresFacture m) => conteneur.Column(colonne =>
    {
        colonne.Item().BorderTop(1.2f).BorderBottom(1.2f).BorderColor(Encres.Nuit).PaddingVertical(m.Ligne, Unit.Millimetre)
            .DefaultTextStyle(t => t.Bold().FontColor(Encres.Doux)).Element(c => Ligne(c, "Description", "Motif", "Montant"));

        foreach (ArticleRecu article in recu.Articles)
        {
            colonne.Item().BorderBottom(0.6f).BorderColor(Encres.Trait).PaddingVertical(m.Ligne, Unit.Millimetre)
                .Element(c => Ligne(c, article.Description, article.Motif, RecuImprimable.Fcfa(article.Montant)));
        }

        colonne.Item().PaddingTop(m.Ligne * 1.2f, Unit.Millimetre).AlignRight().Row(rangee =>
        {
            rangee.Spacing(m.Marge * 0.8f, Unit.Millimetre);
            rangee.AutoItem().Text("Total").FontSize(m.Total).Bold().FontColor(Encres.Nuit);
            rangee.AutoItem().Montant(recu, m.Total, Encres.Nuit);
        });

        if (recu.Solde is not null)
        {
            colonne.Item().PaddingTop(m.Ligne * 0.4f, Unit.Millimetre).AlignRight().Text(recu.Solde).FontSize(m.Petit).FontColor(Encres.Doux);
        }
    });

    private static void Ligne(IContainer conteneur, string description, string motif, string montant) => conteneur.Row(rangee =>
    {
        rangee.Spacing(8);
        rangee.RelativeItem(31).Text(description).Bold();
        rangee.RelativeItem(44).Text(motif);
        rangee.RelativeItem(25).AlignRight().Text(montant);
    });

    private static string LireLogoShwo()
    {
        using Stream flux = typeof(StyleFacture).Assembly.GetManifestResourceStream("logo-shwo.svg")!;
        using StreamReader lecteur = new(flux);
        return lecteur.ReadToEnd();
    }
}
