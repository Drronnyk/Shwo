using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shwo.Application.Recus;
using Shwo.Domain.Centres;

namespace Shwo.Infrastructure.Recus;

/// <summary>
/// Les reçus en PDF, dessinés avec QuestPDF. Un style = une classe dans ce dossier ; en ajouter un,
/// c'est une valeur dans <see cref="StyleRecu"/>, une classe et une ligne dans <see cref="Composer"/>.
/// </summary>
/// <remarks>
/// La licence Community de QuestPDF est gratuite sous 1 million de dollars de revenus par an ; au-delà, elle devient payante.
/// </remarks>
public sealed class GenerateurRecu : IGenerateurRecu
{
    /// <summary>Assez fin pour l'impression, assez léger pour une connexion mobile.</summary>
    private const int PointsParPouce = 200;

    static GenerateurRecu()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Pdf(RecuImprimable recu, StyleRecu style) => Document(recu, style).GeneratePdf();

    public byte[] Image(RecuImprimable recu, StyleRecu style) => Pages(recu, style).First();

    internal int NombreDePages(RecuImprimable recu, StyleRecu style) => Pages(recu, style).Count();

    private static IEnumerable<byte[]> Pages(RecuImprimable recu, StyleRecu style) =>
        Document(recu, style).GenerateImages(new ImageGenerationSettings { RasterDpi = PointsParPouce, ImageFormat = ImageFormat.Png });

    private static Document Document(RecuImprimable recu, StyleRecu style) =>
        QuestPDF.Fluent.Document.Create(document => document.Page(page => Composer(page, recu, style)))
            .WithMetadata(new DocumentMetadata { Title = $"{Titre(recu, style)} {recu.Numero}", Author = recu.EnTete.Nom, Language = "fr" });

    private static string Titre(RecuImprimable recu, StyleRecu style) =>
        style is StyleRecu.FactureA4 or StyleRecu.FactureA5 ? StyleFacture.Titre : recu.Titre;

    private static void Composer(PageDescriptor page, RecuImprimable recu, StyleRecu style)
    {
        page.PageColor(Encres.Blanc);
        page.DefaultTextStyle(texte => texte.FontFamily("Lato").FontSize(9).FontColor(Encres.Texte));

        switch (style)
        {
            case StyleRecu.Moderne:
                StyleModerne.Composer(page, recu);
                break;
            case StyleRecu.FactureA4:
                StyleFacture.Composer(page, recu, MesuresFacture.A4);
                break;
            case StyleRecu.FactureA5:
                StyleFacture.Composer(page, recu, MesuresFacture.A5);
                break;
            case StyleRecu.Compact:
                StyleCompact.Composer(page, recu);
                break;
            default:
                StyleClassique.Composer(page, recu);
                break;
        }
    }
}
