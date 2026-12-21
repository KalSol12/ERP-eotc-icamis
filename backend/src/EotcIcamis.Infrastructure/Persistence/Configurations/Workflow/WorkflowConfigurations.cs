using EotcIcamis.Workflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Workflow;

public class WorkflowDefinitionConfiguration : IEntityTypeConfiguration<WorkflowDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowDefinition> builder)
    {
        builder.ToTable("workflow_definitions", WorkflowDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.Property(x => x.Domain).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.Domain, x.Code }).IsUnique();

        builder.HasMany(x => x.Stages)
            .WithOne()
            .HasForeignKey(stage => stage.WorkflowDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WorkflowStageConfiguration : IEntityTypeConfiguration<WorkflowStage>
{
    public void Configure(EntityTypeBuilder<WorkflowStage> builder)
    {
        builder.ToTable("workflow_stages", WorkflowDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.Property(x => x.MinAmount).HasPrecision(18, 2);
        builder.Property(x => x.MaxAmount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.WorkflowDefinitionId, x.Sequence }).IsUnique();
    }
}

public class ApprovalMatrixConfiguration : IEntityTypeConfiguration<ApprovalMatrix>
{
    public void Configure(EntityTypeBuilder<ApprovalMatrix> builder)
    {
        builder.ToTable("approval_matrix", WorkflowDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Domain).HasMaxLength(100).IsRequired();
        builder.Property(x => x.MinAmount).HasPrecision(18, 2);
        builder.Property(x => x.MaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.EligibleRoleCode).HasMaxLength(100);
        builder.Property(x => x.EligiblePositionCode).HasMaxLength(100);
        builder.Property(x => x.EligiblePermissionCode).HasMaxLength(200);
        builder.HasIndex(x => new { x.ChurchId, x.Domain, x.StageSequence });
    }
}

public class WorkflowInstanceConfiguration : IEntityTypeConfiguration<WorkflowInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowInstance> builder)
    {
        builder.ToTable("workflow_instances", WorkflowDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Domain).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SubjectType).HasMaxLength(200).IsRequired();
        builder.Property(x => x.SubjectId).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.ChurchId, x.SubjectType, x.SubjectId });
        builder.HasIndex(x => new { x.ChurchId, x.Status });

        builder.HasMany(x => x.Actions)
            .WithOne()
            .HasForeignKey(action => action.WorkflowInstanceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WorkflowStageActionConfiguration : IEntityTypeConfiguration<WorkflowStageAction>
{
    public void Configure(EntityTypeBuilder<WorkflowStageAction> builder)
    {
        builder.ToTable("workflow_stage_actions", WorkflowDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ActorUserName).HasMaxLength(200);
        builder.Property(x => x.Comment).HasMaxLength(1000);
        builder.HasIndex(x => new { x.WorkflowInstanceId, x.StageSequence });
    }
}

public class DelegationConfiguration : IEntityTypeConfiguration<Delegation>
{
    public void Configure(EntityTypeBuilder<Delegation> builder)
    {
        builder.ToTable("delegations", WorkflowDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Domain).HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.DelegateUserId, x.IsActive });
    }
}
