using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class FactureConfiguration : IEntityTypeConfiguration<Facture>
{
    public void Configure(EntityTypeBuilder<Facture> builder)
    {
        builder.ToTable("factures");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();
        builder.HasIndex(f => f.Numero).IsUnique();
        builder.Property(f => f.Forfait).HasMaxLength(Forfait.LongueurMaxNom).IsRequired();
        builder.Property(f => f.TauxTva).HasPrecision(5, 2);
        builder.Property(f => f.Reference).HasMaxLength(Facture.LongueurMaxReference);
        builder.HasOne<Centre>().WithMany().HasForeignKey(f => f.CentreId).OnDelete(DeleteBehavior.Restrict);

        // Une seule facture par échéance, même si deux instances de l'API vérifiaient au même moment. Les annulées ne comptent pas.
        builder.HasIndex(f => new { f.CentreId, f.Echeance }).IsUnique().HasFilter($"\"Statut\" <> '{nameof(StatutFacture.Annulee)}'");
    }
}

internal sealed class EmetteurFacturesConfiguration : IEntityTypeConfiguration<EmetteurFactures>
{
    public void Configure(EntityTypeBuilder<EmetteurFactures> builder)
    {
        builder.ToTable("emetteur_factures");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Nom).HasMaxLength(EmetteurFactures.LongueurMaxNom).IsRequired();
        builder.Property(e => e.Adresse).HasMaxLength(EmetteurFactures.LongueurMaxTexte);
        builder.Property(e => e.Telephone).HasMaxLength(EmetteurFactures.LongueurMaxTexte);
        builder.Property(e => e.Email).HasMaxLength(EmetteurFactures.LongueurMaxTexte);
        builder.Property(e => e.NumeroContribuable).HasMaxLength(EmetteurFactures.LongueurMaxTexte);
        builder.Property(e => e.TauxTva).HasPrecision(5, 2);
        builder.Property(e => e.ConsignesPaiement).HasMaxLength(EmetteurFactures.LongueurMaxConsignes);
    }
}
