using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class MembrePersonnelConfiguration : IEntityTypeConfiguration<MembrePersonnel>
{
    public void Configure(EntityTypeBuilder<MembrePersonnel> builder)
    {
        builder.ToTable("membres_personnel");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Nom).HasMaxLength(MembrePersonnel.LongueurMaxNom).IsRequired();
        builder.Property(m => m.Prenom).HasMaxLength(MembrePersonnel.LongueurMaxNom).IsRequired();
        builder.Property(m => m.Telephone).IsRequired();
        builder.Property(m => m.Email).HasMaxLength(MembrePersonnel.LongueurMaxEmail);
        // Une adresse ne sert qu'une fois dans un centre ; plusieurs membres sans adresse restent possibles.
        builder.HasIndex(ShwoDbContext.ColonneCentre, nameof(MembrePersonnel.Email)).IsUnique().HasFilter("\"Email\" IS NOT NULL");

        // Les langues tiennent dans une colonne uuid[] : une liste courte, toujours lue avec le membre,
        // qui ne justifie pas une table de liaison. EF passe par le champ privé, la propriété est en lecture seule.
        builder.PrimitiveCollection(m => m.LanguesEnseignees)
            .HasField("_languesEnseignees")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired();

        builder.OwnsMany(m => m.NiveauxEnseignes, niveaux =>
        {
            niveaux.ToTable("membres_personnel_niveaux");
            niveaux.WithOwner().HasForeignKey("MembrePersonnelId");
            niveaux.HasKey("MembrePersonnelId", nameof(NiveauEnseigne.LangueId), nameof(NiveauEnseigne.Niveau));
        });
        builder.Navigation(m => m.NiveauxEnseignes).HasField("_niveauxEnseignes").UsePropertyAccessMode(PropertyAccessMode.Field);

        // Le dossier tient dans la même table. Tout est null sur une fiche créée avant ces champs.
        builder.ComplexProperty(m => m.Piece, piece =>
        {
            piece.Property(p => p.Type).HasColumnName("PieceType");
            piece.Property(p => p.Numero).HasColumnName("PieceNumero").HasMaxLength(PieceIdentite.LongueurMaxNumero);
            piece.Property(p => p.ExpireLe).HasColumnName("PieceExpireLe");
        });
        builder.ComplexProperty(m => m.Contrat, contrat =>
        {
            contrat.Property(c => c.Type).HasColumnName("ContratType");
            contrat.Property(c => c.Debut).HasColumnName("ContratDebut");
            contrat.Property(c => c.Fin).HasColumnName("ContratFin");
        });
        // OwnsOne et non ComplexProperty pour l'état civil et la paie : aucun de leurs champs n'est obligatoire.
        builder.OwnsOne(m => m.EtatCivil, etatCivil =>
        {
            etatCivil.Property(e => e.DateNaissance).HasColumnName("DateNaissance");
            etatCivil.Property(e => e.LieuNaissance).HasColumnName("LieuNaissance").HasMaxLength(EtatCivil.LongueurMaxTexte);
            etatCivil.Property(e => e.Sexe).HasColumnName("Sexe");
            etatCivil.Property(e => e.Nationalite).HasColumnName("Nationalite").HasMaxLength(2);
            etatCivil.Property(e => e.Ville).HasColumnName("Ville").HasMaxLength(EtatCivil.LongueurMaxTexte);
            etatCivil.Property(e => e.Quartier).HasColumnName("Quartier").HasMaxLength(EtatCivil.LongueurMaxTexte);
        });
        builder.OwnsOne(m => m.Paie, paie =>
        {
            paie.Property(p => p.Mode).HasColumnName("PaieMode");
            paie.Property(p => p.Remuneration).HasColumnName("PaieRemuneration");
            paie.Property(p => p.MobileMoney).HasColumnName("PaieMobileMoney");
            paie.Property(p => p.NumeroCnps).HasColumnName("PaieNumeroCnps").HasMaxLength(Paie.LongueurMaxNumeroCnps);
            paie.Property(p => p.CompteBancaire).HasColumnName("PaieCompteBancaire").HasMaxLength(Paie.LongueurMaxCompteBancaire);
        });
        builder.ComplexProperty(m => m.Urgence, urgence =>
        {
            urgence.Property(u => u.Nom).HasColumnName("UrgenceNom").HasMaxLength(ContactUrgence.LongueurMaxNom);
            urgence.Property(u => u.Lien).HasColumnName("UrgenceLien").HasMaxLength(ContactUrgence.LongueurMaxLien);
            urgence.Property(u => u.Telephone).HasColumnName("UrgenceTelephone");
        });
        builder.Property(m => m.Certifications).HasMaxLength(MembrePersonnel.LongueurMaxCertifications);
        builder.PrimitiveCollection(m => m.JoursDisponibles)
            .HasField("_joursDisponibles")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired()
            .HasDefaultValueSql("'{}'")
            .ElementType(jour => jour.HasConversion<string>());

        builder.HasOne<Site>().WithMany().HasForeignKey(m => m.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(m => new { m.Nom, m.Prenom });
    }
}
