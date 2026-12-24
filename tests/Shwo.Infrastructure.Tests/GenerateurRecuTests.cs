using System.Buffers.Binary;
using System.Text;
using Shwo.Application.Recus;
using Shwo.Domain.Centres;
using Shwo.Infrastructure.Recus;

namespace Shwo.Infrastructure.Tests;

/// <summary>Le vrai moteur PDF : chaque style produit un fichier valide, d'une seule page même quand tout est rempli au maximum.</summary>
public class GenerateurRecuTests
{
    private static readonly GenerateurRecu Generateur = new();

    private static RecuImprimable Recu(string? mentions = null, string? adresse = null, byte[]? logo = null, string? annulation = null) => new(
        "Reçu de paiement",
        ["REC-000042", "REC-000043"],
        new DateOnly(2027, 3, 20),
        new EnTeteRecu("BingDeutsch", "Akwa", adresse, "6 77 12 34 56 · contact@bingdeutsch.cm", "Agrément n° 123/MINEFOP · Contribuable n° M0123", mentions),
        annulation,
        "Aïcha Mbarga",
        "Orange Money",
        "OM-4521",
        [new("Reçu de", "Aïcha Mbarga"), new("Pour", "Cours d'anglais, niveau B1"), new("Règlement", "Orange Money, référence OM-4521")],
        [new("Frais de cours", "Cours d'anglais, niveau B1", 50_000m), new("Livre", "Headway B1, 1 exemplaire", 12_500m)],
        "Reste à payer à ce jour : 15 000 FCFA",
        logo);

    public static TheoryData<StyleRecu> Styles => [.. Enum.GetValues<StyleRecu>()];

    [Theory]
    [MemberData(nameof(Styles))]
    public void Chaque_style_donne_un_pdf_et_une_image(StyleRecu style)
    {
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(Generateur.Pdf(Recu(), style)[..5]));
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], Generateur.Image(Recu(annulation: "Paiement annulé : erreur"), style)[..4]);
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void Un_recu_rempli_au_maximum_tient_sur_une_page(StyleRecu style)
    {
        RecuImprimable plein = Recu(
            string.Concat(Enumerable.Repeat("Mention ", 63))[..Centre.LongueurMaxMentionsRecu],
            string.Concat(Enumerable.Repeat("Adresse ", 25))[..Centre.LongueurMaxAdresse],
            annulation: "Paiement annulé : " + string.Concat(Enumerable.Repeat("motif ", 41)));

        Assert.Equal(1, Generateur.NombreDePages(plein, style));
    }

    [Theory]
    [InlineData(StyleRecu.FactureA4, 210, 297)]
    [InlineData(StyleRecu.FactureA5, 148, 210)]
    public void La_facture_a_la_taille_de_sa_feuille(StyleRecu style, int largeur, int hauteur)
    {
        // Un PNG écrit sa taille en pixels aux octets 16 à 23 ; l'image est dessinée à 200 points par pouce.
        byte[] png = Generateur.Image(Recu(), style);

        Assert.Equal(largeur, Millimetres(png.AsSpan(16, 4)), tolerance: 1);
        Assert.Equal(hauteur, Millimetres(png.AsSpan(20, 4)), tolerance: 1);
    }

    private static double Millimetres(ReadOnlySpan<byte> pixels) => BinaryPrimitives.ReadInt32BigEndian(pixels) / 200.0 * 25.4;

    [Theory]
    [MemberData(nameof(Styles))]
    public void Un_logo_illisible_n_empeche_pas_d_imprimer_le_recu(StyleRecu style)
    {
        Assert.NotEmpty(Generateur.Pdf(Recu(logo: [1, 2, 3]), style));
    }
}
