using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;
using MangaTranslator.Infrastructure.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MangaTranslator.Infrastructure.Persistence.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    private const int EnumLength = 40;
    private const int StorageKeyLength = 200;

    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("projects");
        builder.Property(project => project.Id).ValueGeneratedNever();
        builder.Property(project => project.Name).HasMaxLength(CreateProjectHandler.MaxNameLength);
        builder.Property(project => project.Status).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(project => project.TargetLanguage).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(project => project.SourceLanguage).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(project => project.FailureReason).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(project => project.FailureReference).HasMaxLength(EnumLength);
        builder.HasIndex(project => new { project.OwnerId, project.CreatedAt });
        builder.HasIndex(project => project.CreatedAt)
            .HasDatabaseName("IX_projects_waiting")
            .HasFilter("\"Status\" = 'Importing'");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(project => project.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsMany(project => project.UploadedFiles, files =>
        {
            files.ToTable("uploaded_files");
            files.WithOwner().HasForeignKey("ProjectId");
            files.HasKey("ProjectId", nameof(UploadedFile.Order));
            files.Property(file => file.Order).ValueGeneratedNever();
            files.Property(file => file.OriginalName).HasMaxLength(FileNames.MaxLength);
            files.Property(file => file.Kind).HasConversion<string>().HasMaxLength(EnumLength);
            files.Property(file => file.StorageKey).HasMaxLength(StorageKeyLength);
        });

        builder.OwnsMany(project => project.SkippedFiles, files =>
        {
            files.ToTable("skipped_files");
            files.WithOwner().HasForeignKey("ProjectId");
            files.Property<int>("Id");
            files.HasKey("Id");
            files.Property(file => file.OriginalName).HasMaxLength(FileNames.MaxLength);
            files.Property(file => file.Reason).HasConversion<string>().HasMaxLength(EnumLength);
        });

        builder.HasMany(project => project.Pages)
            .WithOne()
            .HasForeignKey("ProjectId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PageConfiguration : IEntityTypeConfiguration<Page>
{
    public void Configure(EntityTypeBuilder<Page> builder)
    {
        builder.ToTable("pages");
        builder.Property(page => page.Id).ValueGeneratedNever();
        builder.Property(page => page.OriginalName).HasMaxLength(FileNames.MaxLength);
        builder.Property(page => page.StorageKey).HasMaxLength(200);
        builder.Property(page => page.Format).HasConversion<string>().HasMaxLength(40);
        builder.HasIndex("ProjectId", nameof(Page.Number)).IsUnique();
    }
}

internal sealed class PendingDeletionConfiguration : IEntityTypeConfiguration<PendingDeletionRecord>
{
    public void Configure(EntityTypeBuilder<PendingDeletionRecord> builder)
    {
        builder.ToTable("pending_file_deletions");
        builder.Property(deletion => deletion.Folder).HasMaxLength(200);
        builder.HasIndex(deletion => deletion.NotBefore);
    }
}

internal sealed class WorkerHeartbeatConfiguration : IEntityTypeConfiguration<WorkerHeartbeatRecord>
{
    public void Configure(EntityTypeBuilder<WorkerHeartbeatRecord> builder)
    {
        builder.ToTable("worker_heartbeats");
        builder.HasKey(heartbeat => heartbeat.WorkerName);
        builder.Property(heartbeat => heartbeat.WorkerName).HasMaxLength(100);
        builder.Property(heartbeat => heartbeat.Dependencies).HasColumnType("jsonb");
    }
}
