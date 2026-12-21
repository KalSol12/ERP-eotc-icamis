using EotcIcamis.Core.Abstractions;
using EotcIcamis.Workflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>
/// Owns the <c>workflow</c> schema: the shared approval engine's definitions, running instances and
/// delegations (Blueprint sections 6 and 9.4). One engine serves every department, so this schema is
/// configuration-driven rather than departmental.
/// </summary>
public class WorkflowDbContext : AppDbContextBase
{
    public const string Schema = "workflow";

    public WorkflowDbContext(DbContextOptions<WorkflowDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Workflow")
    {
    }

    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();

    public DbSet<WorkflowStage> WorkflowStages => Set<WorkflowStage>();

    public DbSet<ApprovalMatrix> ApprovalMatrix => Set<ApprovalMatrix>();

    public DbSet<WorkflowInstance> WorkflowInstances => Set<WorkflowInstance>();

    public DbSet<WorkflowStageAction> WorkflowStageActions => Set<WorkflowStageAction>();

    public DbSet<Delegation> Delegations => Set<Delegation>();
}
