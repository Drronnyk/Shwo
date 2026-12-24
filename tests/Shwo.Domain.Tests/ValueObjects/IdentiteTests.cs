using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.ValueObjects;

/// <summary>La pièce d'identité et l'état civil, partagés par les fiches de personnes.</summary>
public class IdentiteTests
{
    private static readonly DateOnly Le20Mai2027 = new(2027, 5, 20);

    private static EtatCivil Creer(DateOnly? naissance, Sexe? sexe = null, string? nationalite = null, string? ville = null) =>
        EtatCivil.Creer(naissance, null, sexe, nationalite, ville, null, Le20Mai2027);

    [Fact]
    public void Le_numero_de_piece_est_range_en_majuscules()
    {
        Assert.Equal("AA123456", PieceIdentite.Creer(TypePiece.Passeport, " aa123456 ", null).Numero);
    }

    [Fact]
    public void Une_piece_sans_type_ou_sans_numero_est_refusee()
    {
        Assert.Throws<ArgumentException>(() => PieceIdentite.Creer(default, "123", null));
        Assert.Throws<ArgumentException>(() => PieceIdentite.Creer(TypePiece.Cni, " ", null));
        Assert.Throws<ArgumentException>(() => PieceIdentite.Creer(TypePiece.Cni, new string('1', 51), null));
    }

    [Fact]
    public void Un_acte_de_naissance_n_expire_pas()
    {
        Assert.Throws<ArgumentException>(() => PieceIdentite.Creer(TypePiece.ActeNaissance, "2010/123", new DateOnly(2030, 1, 1)));
    }

    [Fact]
    public void Une_date_de_naissance_future_ou_trop_ancienne_est_refusee()
    {
        Assert.Throws<ArgumentException>(() => Creer(default(DateOnly)));
        Assert.Throws<ArgumentException>(() => Creer(Le20Mai2027));
        Assert.Throws<ArgumentException>(() => Creer(new DateOnly(1900, 1, 1)));
    }

    [Fact]
    public void Sans_date_de_naissance_on_ne_dit_pas_que_la_personne_est_mineure()
    {
        Assert.False(Creer(null).EstMineur(Le20Mai2027));
    }

    [Theory]
    [InlineData("Cameroun")]
    [InlineData("C1")]
    public void Une_nationalite_qui_n_est_pas_un_code_de_pays_est_refusee(string nationalite)
    {
        Assert.Throws<ArgumentException>(() => Creer(new DateOnly(1998, 4, 12), nationalite: nationalite));
    }

    [Fact]
    public void Les_champs_facultatifs_sont_nettoyes()
    {
        EtatCivil etatCivil = Creer(new DateOnly(1998, 4, 12), nationalite: "cm", ville: "  ");

        Assert.Equal("CM", etatCivil.Nationalite);
        Assert.Null(etatCivil.Ville);
        Assert.Throws<ArgumentException>(() => Creer(new DateOnly(1998, 4, 12), sexe: (Sexe)9));
    }

    [Fact]
    public void Ne_un_29_fevrier_on_est_majeur_le_28_fevrier()
    {
        EtatCivil etatCivil = Creer(new DateOnly(2008, 2, 29));

        Assert.True(etatCivil.EstMineur(new DateOnly(2026, 2, 27)));
        Assert.False(etatCivil.EstMineur(new DateOnly(2026, 2, 28)));
    }
}
