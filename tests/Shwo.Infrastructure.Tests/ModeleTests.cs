using Microsoft.EntityFrameworkCore;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

public class ModeleTests
{
    [Fact]
    public void Les_migrations_sont_a_jour_avec_le_modele()
    {
        // Échoue si quelqu'un change une configuration EF sans créer la migration correspondante.
        using ShwoDbContext db = new ShwoDbContextFactory().CreateDbContext([]);

        Assert.False(db.Database.HasPendingModelChanges());
    }
}
