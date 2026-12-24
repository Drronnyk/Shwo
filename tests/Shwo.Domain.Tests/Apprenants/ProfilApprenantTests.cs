using Shwo.Domain.Apprenants;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Apprenants;

public class ProfilApprenantTests
{
    private static readonly DateOnly Le20Mai2027 = new(2027, 5, 20);
    private static readonly PieceIdentite Cni = PieceIdentite.Creer(TypePiece.Cni, "123456789", null);
    private static readonly Responsable Mere = Responsable.Creer("Rose Mbarga", Filiation.Mere, Telephone.Creer("699887766"));

    private static EtatCivil Ne(DateOnly le) => EtatCivil.Creer(le, null, null, null, null, null, Le20Mai2027);

    private static ProfilApprenant Profil(
        EtatCivil? etatCivil = null, NiveauEtudes? niveau = null, string? profession = null, Objectif? objectif = null, Responsable? responsable = null) =>
        ProfilApprenant.Creer(Cni, etatCivil ?? Ne(new DateOnly(1998, 4, 12)), niveau, profession, objectif, responsable, Le20Mai2027);

    [Fact]
    public void Sans_piece_ou_sans_date_de_naissance_le_profil_est_refuse()
    {
        EtatCivil etatCivil = Ne(new DateOnly(1998, 4, 12));

        Assert.Throws<ArgumentException>(() => ProfilApprenant.Creer(null, etatCivil, null, null, null, null, Le20Mai2027));
        Assert.Throws<ArgumentException>(() => ProfilApprenant.Creer(Cni, null, null, null, null, null, Le20Mai2027));
        EtatCivil sansDate = EtatCivil.Creer(null, "Douala", null, null, null, null, Le20Mai2027);
        Assert.Throws<ArgumentException>(() => ProfilApprenant.Creer(Cni, sansDate, null, null, null, null, Le20Mai2027));
    }

    [Fact]
    public void Un_mineur_doit_avoir_un_parent_ou_tuteur()
    {
        EtatCivil mineur = Ne(new DateOnly(2009, 5, 21)); // 18 ans demain

        ArgumentException refus = Assert.Throws<ArgumentException>(() => Profil(mineur));

        Assert.Contains("mineur", refus.Message);
        Assert.Equal(Mere, Profil(mineur, responsable: Mere).Responsable);
    }

    [Fact]
    public void Le_jour_de_ses_18_ans_on_est_majeur()
    {
        Assert.Null(Profil(Ne(new DateOnly(2009, 5, 20))).Responsable);
    }

    [Fact]
    public void Un_adulte_peut_aussi_avoir_un_parent_ou_tuteur()
    {
        Assert.Equal(Mere, Profil(responsable: Mere).Responsable);
    }

    [Fact]
    public void Une_profession_vide_vaut_null_et_une_valeur_inconnue_est_refusee()
    {
        Assert.Null(Profil(profession: "  ").Profession);
        Assert.Throws<ArgumentException>(() => Profil(niveau: (NiveauEtudes)99));
        Assert.Throws<ArgumentException>(() => Profil(objectif: (Objectif)99));
    }

    [Fact]
    public void Un_parent_ou_tuteur_a_un_nom_et_une_filiation()
    {
        Assert.Throws<ArgumentException>(() => Responsable.Creer(" ", Filiation.Pere, Mere.Telephone));
        Assert.Throws<ArgumentException>(() => Responsable.Creer("Rose", default, Mere.Telephone));
    }

    [Fact]
    public void Renseigner_remplace_tout_le_profil()
    {
        Apprenant apprenant = Apprenant.Creer(
            "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Guid.NewGuid());
        apprenant.Renseigner(Profil(niveau: NiveauEtudes.Licence, profession: "Infirmière", objectif: Objectif.Visa, responsable: Mere));
        Assert.Equal(Cni, apprenant.Piece);
        Assert.Equal(NiveauEtudes.Licence, apprenant.NiveauEtudes);
        Assert.Equal(Mere, apprenant.Responsable);

        apprenant.Renseigner(Profil());

        Assert.Null(apprenant.NiveauEtudes);
        Assert.Null(apprenant.Profession);
        Assert.Null(apprenant.Objectif);
        Assert.Null(apprenant.Responsable);
    }

    [Fact]
    public void Un_apprenant_archive_ne_peut_plus_etre_renseigne()
    {
        Apprenant apprenant = Apprenant.Creer(
            "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Guid.NewGuid());
        apprenant.Archiver(DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() => apprenant.Renseigner(Profil()));
    }
}
