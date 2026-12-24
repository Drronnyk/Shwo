using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shwo.Application.Recus;

namespace Shwo.Infrastructure.Recus;

/// <summary>Les couleurs de la charte (docs/charte-graphique.md), pour le papier.</summary>
internal static class Encres
{
    public static readonly Color Blanc = Color.FromHex("#ffffff");
    public static readonly Color Nuit = Color.FromHex("#1c1236");
    public static readonly Color Texte = Color.FromHex("#2a2236");
    public static readonly Color Doux = Color.FromHex("#655c79");
    public static readonly Color Trait = Color.FromHex("#ddd6ea");
    public static readonly Color Violet = Color.FromHex("#6439d2");
    public static readonly Color Lavande = Color.FromHex("#eee8fc");
    public static readonly Color Rouge = Color.FromHex("#a63b2b");
}

/// <summary>Les morceaux communs aux styles : le logo, les lignes, l'annulation, le pied.</summary>
internal static class Elements
{
    public const string Remerciement = "Merci de votre confiance. Conservez ce reçu : il est nécessaire à toute réclamation.";

    /// <summary>L'icône de web/public/marque/icone.svg, pour un centre qui n'a pas importé la sienne.</summary>
    private const string LogoShwo = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 120"><defs><linearGradient id="d" x1="30" y1="0" x2="90" y2="120" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#3f1d82"/><stop offset=".55" stop-color="#6439d2"/><stop offset="1" stop-color="#ddd1f9"/></linearGradient></defs><rect width="120" height="120" rx="28" fill="url(#d)"/><path d="M96 88V66a22 22 0 0 0-44 0a22 22 0 0 0 22 22Z" fill="#ffffff" fill-opacity="0.6"/><path d="M24 76V54a22 22 0 0 1 44 0a22 22 0 0 1-22 22Z" fill="#ffffff"/></svg>
        """;

    public static void Logo(this IContainer conteneur, byte[]? logo, float cote)
    {
        IContainer cadre = conteneur.Width(cote).Height(cote);
        if (LireImage(logo) is Image image)
        {
            cadre.AlignMiddle().Image(image).FitArea();
        }
        else
        {
            cadre.Svg(LogoShwo);
        }
    }

    /// <summary>Nom du centre, site, adresse, contacts et numéros officiels.</summary>
    public static void Coordonnees(this IContainer conteneur, EnTeteRecu enTete, float tailleNom, Color nom, Color detail) =>
        conteneur.Column(colonne =>
        {
            colonne.Item().Text(enTete.Nom).FontSize(tailleNom).Bold().FontColor(nom);
            foreach (string ligne in new[] { $"Site de {enTete.Site}", enTete.Adresse, enTete.Contacts, enTete.NumerosOfficiels }.OfType<string>())
            {
                colonne.Item().Text(ligne).FontSize(8).FontColor(detail);
            }
        });

    public static void Lignes(this IContainer conteneur, IReadOnlyList<LigneRecu> lignes, float espace) =>
        conteneur.Column(colonne =>
        {
            colonne.Spacing(espace);
            foreach (LigneRecu ligne in lignes)
            {
                colonne.Item().Row(rangee =>
                {
                    rangee.ConstantItem(62).Text(ligne.Libelle).FontColor(Encres.Doux);
                    rangee.RelativeItem().Text(ligne.Valeur);
                });
            }
        });

    public static void Annulation(this ColumnDescriptor colonne, string? annulation)
    {
        if (annulation is not null)
        {
            colonne.Item().Border(1).BorderColor(Encres.Rouge).Padding(6).Text(annulation).Bold().FontColor(Encres.Rouge);
        }
    }

    /// <summary>Le montant ; barré quand le reçu est annulé.</summary>
    public static void Montant(this IContainer conteneur, RecuImprimable recu, float taille, Color couleur) =>
        conteneur.Text(texte =>
        {
            TextSpanDescriptor montant = texte.Span(RecuImprimable.Fcfa(recu.Montant)).FontSize(taille).Bold().FontColor(couleur);
            if (recu.Annulation is not null)
            {
                montant.Strikethrough();
            }
        });

    /// <summary>Le remerciement et les mentions du centre à gauche, la place du cachet à droite.</summary>
    public static void Pied(this IContainer conteneur, string? mentions, float hauteurCachet) =>
        conteneur.Row(rangee =>
        {
            rangee.Spacing(18);
            rangee.RelativeItem().AlignBottom().Column(colonne =>
            {
                colonne.Spacing(4);
                colonne.Item().Text(Remerciement).FontSize(8).FontColor(Encres.Doux);
                if (mentions is not null)
                {
                    colonne.Item().Text(mentions).FontSize(7).FontColor(Encres.Doux);
                }
            });
            rangee.ConstantItem(110).AlignBottom().Column(colonne =>
            {
                colonne.Item().Height(hauteurCachet);
                colonne.Item().BorderTop(0.75f).BorderColor(Encres.Doux).PaddingTop(3).AlignCenter()
                    .Text("Cachet et signature").FontSize(8).FontColor(Encres.Doux);
            });
        });

    /// <summary>Un logo illisible ne doit jamais empêcher de remettre un reçu : on retombe sur celui de Shwo.</summary>
    private static Image? LireImage(byte[]? logo)
    {
        if (logo is null)
        {
            return null;
        }

        try
        {
            return Image.FromBinaryData(logo);
        }
        catch (QuestPDF.Drawing.Exceptions.DocumentComposeException)
        {
            return null;
        }
    }
}
