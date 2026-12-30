using Microsoft.EntityFrameworkCore;

namespace MangaTranslator.Infrastructure.Persistence;

public sealed class MangaTranslatorDbContext(DbContextOptions<MangaTranslatorDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MangaTranslatorDbContext).Assembly);
}
