using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;
using Shwo.Infrastructure.Persistance.Conversions;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class CentreConfiguration : IEntityTypeConfiguration<Centre>
{
    public void Configure(EntityTypeBuilder<Centre> builder)
    {
        builder.ToTable("centres");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Nom).HasMaxLength(Centre.LongueurMaxNom).IsRequired();
        builder.Property(c => c.Adresse).HasMaxLength(Centre.LongueurMaxAdresse);
        builder.Property(c => c.Email).HasMaxLength(Centre.LongueurMaxEmail);
        builder.Property(c => c.MentionsRecu).HasMaxLength(Centre.LongueurMaxMentionsRecu);
        builder.Property(c => c.NumeroAgrement).HasMaxLength(Centre.LongueurMaxNumeroOfficiel);
        builder.Property(c => c.NumeroContribuable).HasMaxLength(Centre.LongueurMaxNumeroOfficiel);
        builder.Property(c => c.MessageRelance).HasMaxLength(Centre.LongueurMaxMessageRelance);
        builder.Property(c => c.CreeLe).IsRequired();
        builder.Property(c => c.Actif).IsRequired();

        builder.Property(c => c.ModesPaiement)
            .HasConversion<ModesPaiementConverter, ModesPaiementComparer>()
            .HasMaxLength(200)
            .IsRequired();

        // Le logo vit dans sa propre table : la liste des centres et la vérification des jetons n'en lisent pas les octets.
        builder.OwnsOne(c => c.Logo, logo =>
        {
            logo.ToTable("centres_logos");
            logo.WithOwner().HasForeignKey("CentreId");
            logo.Property(l => l.Contenu).HasColumnType("bytea").IsRequired();
            logo.Property(l => l.TypeMime).HasMaxLength(30).IsRequired();
        });

        // L'abonnement tient dans trois colonnes de la table, vides pour les centres qui n'en ont pas.
        builder.OwnsOne(c => c.Abonnement, abonnement =>
        {
            abonnement.WithOwner().HasForeignKey(ShwoDbContext.ColonneCentre);
            abonnement.Property(a => a.ForfaitId).HasColumnName("ForfaitId");
            abonnement.Property(a => a.Debut).HasColumnName("AbonnementDebut");
            abonnement.Property(a => a.Fin).HasColumnName("AbonnementFin");
            abonnement.HasOne<Forfait>().WithMany().HasForeignKey(a => a.ForfaitId).OnDelete(DeleteBehavior.Restrict);
        });

        // Le dernier numéro de reçu attribué dans ce centre : chaque centre numérote ses reçus à partir de 1.
        // Une colonne technique, que seul ShwoDbContext incrémente : le domaine ne la voit pas.
        builder.Property<long>(ShwoDbContext.ColonneDernierNumeroRecu).HasDefaultValue(0L).IsRequired();
    }
}
