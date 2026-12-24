using System.Text;
using Shwo.Application.Plateforme;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Recus;

namespace Shwo.Infrastructure.Tests;

/// <summary>Le vrai moteur PDF : la facture tient sur une page, avec les coordonnées remplies au maximum ou absentes.</summary>
public class GenerateurFactureTests
{
    private static readonly GenerateurFacture Generateur = new();

    private static FactureImprimable Imprimable(decimal? tva, CoordonneesEmetteur? coordonnees = null)
    {
        Centre centre = Centre.Creer("Goethe Douala", DateTimeOffset.UnixEpoch);
        EmetteurFactures emetteur = new();
        if (coordonnees is not null)
        {
            emetteur.Modifier(coordonnees);
        }

        Facture facture = Facture.Emettre(
            12, centre.Id, "Croissance", Montant.Creer(35_000), tva, new DateOnly(2027, 1, 24), new DateOnly(2027, 1, 31));
        return new FactureImprimable(facture, emetteur, centre);
    }

    [Fact]
    public void Une_facture_sans_coordonnees_ni_tva_donne_un_pdf()
    {
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(Generateur.Pdf(Imprimable(tva: null))[..5]));
    }

    [Fact]
    public void Une_facture_remplie_au_maximum_tient_sur_une_page()
    {
        string texte = string.Concat(Enumerable.Repeat("Mention ", 63));
        CoordonneesEmetteur plein = new(
            texte[..EmetteurFactures.LongueurMaxNom], texte[..EmetteurFactures.LongueurMaxTexte], texte[..EmetteurFactures.LongueurMaxTexte],
            "facturation@exemple.cm", texte[..EmetteurFactures.LongueurMaxTexte], 19.25m, texte[..EmetteurFactures.LongueurMaxConsignes]);

        // Image() exige une page unique.
        byte[] image = Generateur.Image(Imprimable(19.25m, plein));

        Assert.Equal([0x89, 0x50, 0x4E, 0x47], image[..4]);
    }
}
