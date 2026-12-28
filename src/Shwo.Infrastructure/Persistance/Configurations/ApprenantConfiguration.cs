using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class ApprenantConfiguration : IEntityTypeConfiguration<Apprenant>
{
    public void Configure(EntityTypeBuilder<Apprenant> builder)
    {
        builder.ToTable("apprenants");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Nom).HasMaxLength(Apprenant.LongueurMaxNom).IsRequired();
        builder.Property(a => a.Prenom).HasMaxLength(Apprenant.LongueurMaxNom).IsRequired();
        builder.Property(a => a.Telephone).IsRequired();
        builder.Property(a => a.Email).HasMaxLength(Apprenant.LongueurMaxEmail);
        // Une adresse ne sert qu'une fois dans un centre : la base le garantit aussi.
        // Partiel : plusieurs apprenants sans adresse (NULL) restent possibles. Le domaine range les adresses en minuscules.
        builder.HasIndex(ShwoDbContext.ColonneCentre, nameof(Apprenant.Email)).IsUnique().HasFilter("\"Email\" IS NOT NULL");

        // Rangés dans la table des apprenants. Tout est null sur une fiche créée avant ces champs.
        builder.ComplexProperty(a => a.Piece, piece =>
        {
            piece.Property(p => p.Type).HasColumnName("PieceType");
            piece.Property(p => p.Numero).HasColumnName("PieceNumero").HasMaxLength(PieceIdentite.LongueurMaxNumero);
            piece.Property(p => p.ExpireLe).HasColumnName("PieceExpireLe");
        });
        builder.ComplexProperty(a => a.EtatCivil, etatCivil =>
        {
            // Un profil d'apprenant a toujours sa date : c'est elle qui dit à EF si l'état civil est renseigné.
            etatCivil.Property(e => e.DateNaissance).HasColumnName("DateNaissance").IsRequired();
            etatCivil.Property(e => e.LieuNaissance).HasColumnName("LieuNaissance").HasMaxLength(EtatCivil.LongueurMaxTexte);
            etatCivil.Property(e => e.Sexe).HasColumnName("Sexe");
            etatCivil.Property(e => e.Nationalite).HasColumnName("Nationalite").HasMaxLength(2);
            etatCivil.Property(e => e.Ville).HasColumnName("Ville").HasMaxLength(EtatCivil.LongueurMaxTexte);
            etatCivil.Property(e => e.Quartier).HasColumnName("Quartier").HasMaxLength(EtatCivil.LongueurMaxTexte);
        });
        builder.Property(a => a.Profession).HasMaxLength(ProfilApprenant.LongueurMaxProfession);
        builder.ComplexProperty(a => a.Responsable, responsable =>
        {
            responsable.Property(r => r.Nom).HasColumnName("ResponsableNom").HasMaxLength(Responsable.LongueurMaxNom);
            responsable.Property(r => r.Filiation).HasColumnName("ResponsableFiliation");
            responsable.Property(r => r.Telephone).HasColumnName("ResponsableTelephone");
        });

        builder.HasOne<Site>().WithMany().HasForeignKey(a => a.SiteId).OnDelete(DeleteBehavior.Restrict);

        // Pas unique : des frères et sœurs peuvent partager un numéro. L'index accélère la recherche (US-05).
        builder.HasIndex(a => a.Telephone);
        builder.HasIndex(a => new { a.Nom, a.Prenom });
    }
}
