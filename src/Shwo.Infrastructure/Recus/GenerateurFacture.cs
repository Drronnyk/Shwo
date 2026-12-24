using System.Globalization;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Shwo.Application.Plateforme;
using Shwo.Application.Recus;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Infrastructure.Recus;

/// <summary>La facture d'abonnement en A4 : l'émetteur, le centre, le mois facturé, le total et la façon de payer.</summary>
public sealed class GenerateurFacture : IGenerateurFacture
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    static GenerateurFacture()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Pdf(FactureImprimable facture) => Document(facture).GeneratePdf();

    internal byte[] Image(FactureImprimable facture) =>
        Document(facture).GenerateImages(new ImageGenerationSettings { RasterDpi = 110, ImageFormat = ImageFormat.Png }).Single();

    private static Document Document(FactureImprimable f) =>
        QuestPDF.Fluent.Document.Create(document => document.Page(page => Composer(page, f)))
            .WithMetadata(new DocumentMetadata { Title = $"Facture {f.Facture.NumeroLisible}", Author = f.Emetteur.Nom, Language = "fr" });

    private static void Composer(PageDescriptor page, FactureImprimable f)
    {
        (Facture facture, EmetteurFactures emetteur, Centre client) = f;
        page.Size(PageSizes.A4);
        page.Margin(18, Unit.Millimetre);
        page.PageColor(Encres.Blanc);
        page.DefaultTextStyle(texte => texte.FontFamily("Lato").FontSize(10).FontColor(Encres.Texte));

        page.Content().Column(colonne =>
        {
            colonne.Spacing(24);

            colonne.Item().BorderBottom(1.2f).BorderColor(Encres.Nuit).PaddingBottom(14).Row(rangee =>
            {
                rangee.Spacing(12);
                rangee.AutoItem().Logo(null, 48);
                rangee.RelativeItem().Element(c => Partie(
                    c, null, emetteur.Nom, emetteur.Adresse, emetteur.Telephone, emetteur.Email, Contribuable(emetteur.NumeroContribuable)));
                rangee.AutoItem().Column(numero =>
                {
                    numero.Item().AlignRight().Text("Facture").FontSize(18).Bold().FontColor(Encres.Nuit);
                    numero.Item().AlignRight().Text(facture.NumeroLisible).FontSize(12).Bold().FontColor(Encres.Violet);
                    numero.Item().AlignRight().Text($"Émise le {RecuImprimable.DateLongue(facture.EmiseLe)}").FontColor(Encres.Doux);
                });
            });

            colonne.Item().Row(rangee =>
            {
                rangee.RelativeItem().Element(c => Partie(
                    c, "Facturé à", client.Nom, client.Adresse, client.Telephone?.Valeur, client.Email, Contribuable(client.NumeroContribuable)));
                rangee.AutoItem().Column(etat =>
                {
                    (string libelle, string valeur, Color couleur) = Etat(facture);
                    etat.Item().AlignRight().Text(libelle).FontColor(Encres.Doux);
                    etat.Item().AlignRight().Text(valeur).FontSize(13).Bold().FontColor(couleur);
                });
            });

            colonne.Item().Column(lignes =>
            {
                lignes.Item().Background(Encres.Lavande).Padding(8).Row(r => Ligne(r, "Désignation", "Montant", gras: true));
                lignes.Item().BorderBottom(0.75f).BorderColor(Encres.Trait).Padding(8).Row(r => Ligne(
                    r, $"Abonnement à Shwo, forfait {facture.Forfait}, un mois, pour tous les sites du centre",
                    RecuImprimable.Fcfa(facture.HorsTaxe.Valeur)));
                if (facture.TauxTva is decimal taux)
                {
                    lignes.Item().BorderBottom(0.75f).BorderColor(Encres.Trait).Padding(8).Row(r => Ligne(
                        r, $"TVA {taux.ToString("0.##", Francais)} %", RecuImprimable.Fcfa(facture.Tva.Valeur)));
                }

                lignes.Item().Padding(8).Row(rangee =>
                {
                    rangee.RelativeItem().AlignMiddle().Text(facture.TauxTva is null ? "Total" : "Total, taxes comprises").Bold();
                    rangee.AutoItem().Text(RecuImprimable.Fcfa(facture.Montant.Valeur)).FontSize(18).Bold().FontColor(Encres.Nuit);
                });
            });

            if (facture.Statut == StatutFacture.APayer && emetteur.ConsignesPaiement is string consignes)
            {
                colonne.Item().Border(0.75f).BorderColor(Encres.Trait).Padding(10).Column(bloc =>
                {
                    bloc.Item().Text("Comment régler").Bold().FontColor(Encres.Nuit);
                    bloc.Item().PaddingTop(3).Text(consignes);
                });
            }
        });
    }

    private static (string Libelle, string Valeur, Color Couleur) Etat(Facture f) => f.Statut switch
    {
        StatutFacture.Reglee => ("Réglée le", RecuImprimable.DateLongue(f.RegleeLe!.Value), Encres.Violet),
        StatutFacture.Annulee => ("État", "Annulée", Encres.Rouge),
        _ => ("À régler avant le", RecuImprimable.DateLongue(f.Echeance), Encres.Rouge),
    };

    private static string? Contribuable(string? numero) => numero is null ? null : $"Contribuable n° {numero}";

    private static void Ligne(RowDescriptor rangee, string gauche, string droite, bool gras = false)
    {
        rangee.Spacing(12);
        TextBlockDescriptor libelle = rangee.RelativeItem().Text(gauche);
        TextBlockDescriptor valeur = rangee.AutoItem().Text(droite);
        if (gras)
        {
            libelle.Bold();
            valeur.Bold();
        }
    }

    /// <summary>L'émetteur ou le centre : son nom, puis les coordonnées connues.</summary>
    private static void Partie(IContainer conteneur, string? titre, string nom, params string?[] details) =>
        conteneur.Column(colonne =>
        {
            if (titre is not null)
            {
                colonne.Item().Text(titre).FontColor(Encres.Doux);
            }

            colonne.Item().Text(nom).FontSize(13).Bold().FontColor(Encres.Nuit);
            foreach (string detail in details.OfType<string>())
            {
                colonne.Item().Text(detail).FontSize(9).FontColor(Encres.Doux);
            }
        });
}
