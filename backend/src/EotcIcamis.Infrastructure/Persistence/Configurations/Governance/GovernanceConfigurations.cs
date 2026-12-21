using EotcIcamis.Governance.Domain;
using EotcIcamis.Organization.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Governance;

/// <summary>
/// Fluent mappings for the governance module. Every unique key and every reference between
/// tenant-scoped tables is composite with ChurchId (Blueprint sections 2 and 9.5).
/// Cross-module references (PersonId, CommitteeId, OrganizationUnitId, PolicyId) are
/// identifier-only and carry no foreign key, because a module may not depend on another
/// module's tables.
/// </summary>
public class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable("policies", GovernanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TitleAm).HasMaxLength(300);
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // Self-reference for versioning: a policy may supersede another policy in the same church.
        builder.HasOne<Policy>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.SupersedesPolicyId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BoardMeetingConfiguration : IEntityTypeConfiguration<BoardMeeting>
{
    public void Configure(EntityTypeBuilder<BoardMeeting> builder)
    {
        builder.ToTable("board_meetings", GovernanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TitleAm).HasMaxLength(300);
        builder.Property(x => x.Location).HasMaxLength(300);
        builder.Property(x => x.LocationAm).HasMaxLength(300);
        builder.Property(x => x.Agenda).HasMaxLength(5000);
        builder.Property(x => x.Minutes).HasMaxLength(10000);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.MeetingDate });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // OrganizationUnitId and CommitteeId are cross-module references, no foreign key.
    }
}

public class MeetingDecisionConfiguration : IEntityTypeConfiguration<MeetingDecision>
{
    public void Configure(EntityTypeBuilder<MeetingDecision> builder)
    {
        builder.ToTable("meeting_decisions", GovernanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TitleAm).HasMaxLength(300);
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.DecisionText).HasMaxLength(10000).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.BoardMeetingId, x.Sequence });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<BoardMeeting>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.BoardMeetingId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // PersonId references are cross-module (Identity), no foreign key.
    }
}

public class ComplianceRecordConfiguration : IEntityTypeConfiguration<ComplianceRecord>
{
    public void Configure(EntityTypeBuilder<ComplianceRecord> builder)
    {
        builder.ToTable("compliance_records", GovernanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TitleAm).HasMaxLength(300);
        builder.Property(x => x.Requirement).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Evidence).HasMaxLength(5000);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.RecurrenceFrequency).HasMaxLength(50);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.DueDate });
        builder.HasIndex(x => new { x.ChurchId, x.Status });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // PolicyId is a cross-module reference to Governance.Policy, no foreign key.
        // OrganizationUnitId and PersonId are cross-module references, no foreign key.
    }
}
