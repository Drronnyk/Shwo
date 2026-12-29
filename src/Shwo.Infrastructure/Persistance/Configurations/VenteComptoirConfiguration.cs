using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Ventes;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("clients");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Nom).HasMaxLength(Client.LongueurMaxNom).IsRequired();
        builder.Property(c => c.Prenom).HasMaxLength(Client.LongueurMaxNom).IsRequired();
        builder.Property(c => c.Telephone).IsRequired();
        builder.HasOne<Site>().WithMany().HasForeignKey(c => c.SiteId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class VenteComptoirConfiguration : IEntityTypeConfiguration<VenteComptoir>
{
    /// <summary>La colonne cachée de ventes_documents qui mène à la vente au comptoir. Null pour une vente faite dans un dossier.</summary>
    public const string CleVente = "VenteComptoirId";

    public void Configure(EntityTypeBuilder<VenteComptoir> builder)
    {
        builder.ToTable("ventes_comptoir", table => table.HasCheckConstraint(
            "CK_ventes_comptoir_acheteur", "(\"ApprenantId\" IS NULL) <> (\"ClientId\" IS NULL)"));
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();

        builder.HasOne<Site>().WithMany().HasForeignKey(v => v.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Apprenant>().WithMany().HasForeignKey(v => v.ApprenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Client>().WithMany().HasForeignKey(v => v.ClientId).OnDelete(DeleteBehavior.Restrict);

        // Le détail se range avec les ventes des dossiers : un seul compteur de reçus, un seul journal.
        builder.HasOne(v => v.Vente).WithOne().HasForeignKey<VenteDocument>(CleVente).IsRequired(false).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(v => v.Vente).AutoInclude();
    }
}
