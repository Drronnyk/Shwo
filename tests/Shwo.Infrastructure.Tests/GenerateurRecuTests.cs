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
        "REC-000042",
        new DateOnly(2027, 3, 20),
        new EnTeteRecu("BingDeutsch", "Akwa", adresse, "6 77 12 34 56 · contact@bingdeutsch.cm", "Agrément n° 123/MINEFOP · Contribuable n° M0123", mentions),
        annulation,
        [new("Reçu de", "Aïcha Mbarga"), new("Pour", "Cours d'anglais, niveau B1"), new("Règlement", "Orange Money, référence OM-4521")],
        20_000m,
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

    [Fact]
    public void Un_logo_illisible_n_empeche_pas_d_imprimer_le_recu()
    {
        Assert.NotEmpty(Generateur.Pdf(Recu(logo: [1, 2, 3]), StyleRecu.Classique));
    }
}
