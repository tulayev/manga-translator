using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Accounts;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MangaTranslator.Infrastructure.Persistence;

public sealed class MangaTranslatorDbContext(DbContextOptions<MangaTranslatorDbContext> options)
    : IdentityUserContext<ApplicationUser, Guid>(options)
{
    public DbSet<Project> Projects => Set<Project>();

    internal DbSet<PendingDeletionRecord> PendingDeletions => Set<PendingDeletionRecord>();

    internal DbSet<WorkerHeartbeatRecord> WorkerHeartbeats => Set<WorkerHeartbeatRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(MangaTranslatorDbContext).Assembly);
    }
}
