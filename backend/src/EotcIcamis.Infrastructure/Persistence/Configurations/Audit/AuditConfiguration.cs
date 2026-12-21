using EotcIcamis.Audit.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Audit;

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("audit_entries", AuditDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ActorUserName).HasMaxLength(256);
        builder.Property(x => x.IpAddress).HasMaxLength(64);
        builder.Property(x => x.OldValues).HasColumnType("jsonb");
        builder.Property(x => x.NewValues).HasColumnType("jsonb");
        // Church audit history, and entity history such as every change to one voucher.
        builder.HasIndex(x => new { x.ChurchId, x.OccurredAtUtc });
        builder.HasIndex(x => new { x.EntityName, x.EntityId });

        // User activity history, and the full trail of one approval workflow.
        builder.HasIndex(x => new { x.ChurchId, x.ActorUserId, x.OccurredAtUtc });
        builder.HasIndex(x => x.WorkflowInstanceId);
    }
}
