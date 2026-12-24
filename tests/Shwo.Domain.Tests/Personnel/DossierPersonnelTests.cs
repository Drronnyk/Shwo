using Shwo.Domain.Personnel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Personnel;

public class ContratTests
{
    private static readonly DateOnly Debut = new(2027, 1, 4);

    [Fact]
    public void Un_cdi_n_a_pas_de_date_de_fin()
    {
        Contrat contrat = Contrat.Creer(TypeContrat.Cdi, Debut, null);

        Assert.Equal(TypeContrat.Cdi, contrat.Type);
        Assert.Equal(Debut, contrat.Debut);
        Assert.Throws<ArgumentException>(() => Contrat.Creer(TypeContrat.Cdi, Debut, Debut.AddYears(1)));
    }

    [Fact]
    public void La_fin_ne_precede_pas_le_debut()
    {
        Assert.Throws<ArgumentException>(() => Contrat.Creer(TypeContrat.Cdd, Debut, Debut.AddDays(-1)));
        Assert.Equal(Debut, Contrat.Creer(TypeContrat.Vacataire, Debut, Debut).Fin);
    }

    [Fact]
    public void Les_dates_sont_facultatives_mais_pas_le_type()
    {
        Assert.Null(Contrat.Creer(TypeContrat.Stagiaire, null, null).Debut);
        Assert.Throws<ArgumentException>(() => Contrat.Creer(default, Debut, null));
    }
}

public class PaieTests
{
    private static readonly Telephone MobileMoney = Telephone.Creer("677123456");

    [Fact]
    public void Un_montant_dit_toujours_s_il_est_au_mois_ou_a_l_heure()
    {
        Paie paie = Paie.Creer(ModeRemuneration.Horaire, Montant.Creer(3000), null, null, null)!;

        Assert.Equal(ModeRemuneration.Horaire, paie.Mode);
        Assert.Equal(Montant.Creer(3000), paie.Remuneration);
        Assert.Throws<ArgumentException>(() => Paie.Creer(null, Montant.Creer(3000), null, null, null));
        Assert.Throws<ArgumentException>(() => Paie.Creer((ModeRemuneration)9, Montant.Creer(3000), null, null, null));
    }

    [Fact]
    public void Sans_montant_le_mode_ne_veut_rien_dire()
    {
        Paie paie = Paie.Creer(ModeRemuneration.Mensuel, null, " 123-456 ", MobileMoney, " ")!;

        Assert.Null(paie.Mode);
        Assert.Equal("123-456", paie.NumeroCnps);
        Assert.Equal(MobileMoney, paie.MobileMoney);
        Assert.Null(paie.CompteBancaire);
    }

    [Fact]
    public void Une_paie_vide_n_existe_pas()
    {
        Assert.Null(Paie.Creer(ModeRemuneration.Mensuel, null, " ", null, ""));
    }

    [Fact]
    public void Le_texte_de_la_paie_ne_revele_pas_les_montants()
    {
        Paie paie = Paie.Creer(ModeRemuneration.Mensuel, Montant.Creer(250_000), "CNPS-1", MobileMoney, "10005 00001")!;

        Assert.DoesNotContain("250", paie.ToString());
        Assert.DoesNotContain("CNPS-1", paie.ToString());
    }
}

public class ContactUrgenceTests
{
    [Fact]
    public void Une_personne_a_prevenir_a_un_nom_et_un_telephone()
    {
        ContactUrgence contact = ContactUrgence.Creer(" Paul Ngo ", " Frère ", Telephone.Creer("699001122"));

        Assert.Equal("Paul Ngo", contact.Nom);
        Assert.Equal("Frère", contact.Lien);
        Assert.Null(ContactUrgence.Creer("Paul Ngo", " ", Telephone.Creer("699001122")).Lien);
        Assert.Throws<ArgumentException>(() => ContactUrgence.Creer(" ", "Frère", Telephone.Creer("699001122")));
        Assert.Throws<ArgumentNullException>(() => ContactUrgence.Creer("Paul Ngo", "Frère", null!));
    }
}

public class CompleterMembreTests
{
    private static readonly DateTimeOffset Arrivee = new(2027, 5, 20, 8, 30, 0, TimeSpan.Zero);
    private static readonly DossierPersonnel Dossier = new()
    {
        Piece = PieceIdentite.Creer(TypePiece.Cni, "123456789", null),
        Contrat = Contrat.Creer(TypeContrat.Vacataire, null, null),
        AnneesExperience = 5,
        Certifications = " DELF B2 ",
        JoursDisponibles = [DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Monday],
    };

    private static MembrePersonnel Membre(RolePersonnel role) => MembrePersonnel.Creer(
        "Fouda", "Paul", Telephone.Creer("677123456"), null, role, Guid.NewGuid(), [Guid.NewGuid()], Arrivee);

    [Fact]
    public void Un_enseignant_garde_ses_certifications_et_ses_jours_du_lundi_au_dimanche()
    {
        MembrePersonnel paul = Membre(RolePersonnel.Enseignant);

        paul.Completer(Dossier);

        Assert.Equal(Dossier.Piece, paul.Piece);
        Assert.Equal(5, paul.AnneesExperience);
        Assert.Equal("DELF B2", paul.Certifications);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Sunday], paul.JoursDisponibles);
    }

    [Fact]
    public void Les_autres_postes_n_ont_ni_certifications_ni_jours()
    {
        MembrePersonnel secretaire = Membre(RolePersonnel.Secretaire);
        MembrePersonnel mute = Membre(RolePersonnel.Enseignant);
        secretaire.Completer(Dossier);
        mute.Completer(Dossier);
        mute.ChangerDeRole(RolePersonnel.Secretaire, Guid.NewGuid(), []);

        Assert.All([secretaire, mute], m =>
        {
            Assert.Null(m.Certifications);
            Assert.Empty(m.JoursDisponibles);
            Assert.NotNull(m.Contrat);
        });
    }

    [Fact]
    public void Un_dossier_invalide_ne_change_rien()
    {
        MembrePersonnel paul = Membre(RolePersonnel.Enseignant);

        Assert.Throws<ArgumentException>(() => paul.Completer(Dossier with { AnneesExperience = -1 }));
        Assert.Throws<ArgumentException>(() => paul.Completer(Dossier with { AnneesExperience = 61 }));
        Assert.Throws<ArgumentException>(() => paul.Completer(Dossier with { JoursDisponibles = [(DayOfWeek)9] }));
        Assert.Throws<ArgumentException>(() => paul.Completer(Dossier with { NiveauEtudes = (NiveauEtudes)99 }));
        Assert.Throws<ArgumentException>(() => paul.Completer(Dossier with { Piece = null }));
        Assert.Throws<ArgumentException>(() => paul.Completer(Dossier with { Contrat = null }));

        Assert.Null(paul.Piece);
        Assert.Null(paul.Contrat);
    }

    [Fact]
    public void On_ne_complete_pas_un_membre_desactive()
    {
        MembrePersonnel paul = Membre(RolePersonnel.Enseignant);
        paul.Desactiver();

        Assert.Throws<InvalidOperationException>(() => paul.Completer(Dossier));
    }
}
