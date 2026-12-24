using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Plateforme;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class ForfaitConfiguration : IEntityTypeConfiguration<Forfait>
{
    public void Configure(EntityTypeBuilder<Forfait> builder)
    {
        builder.ToTable("forfaits");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();
        builder.Property(f => f.Nom).HasMaxLength(Forfait.LongueurMaxNom).IsRequired();
        builder.Property(f => f.PourQui).HasMaxLength(Forfait.LongueurMaxPourQui).IsRequired();
        builder.Property(f => f.Support).HasMaxLength(Forfait.LongueurMaxSupport).IsRequired();

        // Un objet valeur : ses cinq limites sont cinq colonnes de la même table, sans jointure.
        builder.ComplexProperty(f => f.Limites, limites =>
        {
            limites.Property(l => l.Etudiants).HasColumnName("LimiteEtudiants");
            limites.Property(l => l.Comptes).HasColumnName("LimiteComptes");
            limites.Property(l => l.Emplacements).HasColumnName("LimiteEmplacements");
            limites.Property(l => l.EmailsParMois).HasColumnName("LimiteEmailsParMois");
            limites.Property(l => l.SmsParMois).HasColumnName("LimiteSmsParMois");
        });
    }
}
