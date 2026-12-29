using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.ParishRegistry.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Applies the outcome of a registration workflow to the membership it was raised over: an approved
/// registration becomes active, a rejected one is withdrawn (Blueprint section 6). Living in
/// Infrastructure — the only project that sees both the workflow and the registry — is what keeps the
/// two modules from referencing each other.
/// </summary>
public sealed class ParishMembershipWorkflowHandler : IWorkflowSubjectHandler
{
    private readonly ParishRegistryDbContext _db;
    private readonly IClock _clock;

    public ParishMembershipWorkflowHandler(ParishRegistryDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public string SubjectType => ParishWorkflow.MembershipSubject;

    public async Task ApplyAsync(WorkflowSubjectOutcome outcome, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(outcome.SubjectId, out var membershipId))
        {
            return;
        }

        var membership = await _db.Memberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                candidate => candidate.Id == membershipId && candidate.ChurchId == outcome.ChurchId,
                cancellationToken);

        // Only a registration that is still awaiting a decision is moved. An outcome delivered twice,
        // or delivered after somebody changed the status by hand, must not overwrite the later decision.
        if (membership is null || membership.Status != MembershipStatus.Pending)
        {
            return;
        }

        var effectiveDate = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        membership.Status = outcome.IsApproved ? MembershipStatus.Active : MembershipStatus.Inactive;
        membership.EndedDate = outcome.IsApproved ? null : effectiveDate;

        _db.MembershipStatusEntries.Add(new MembershipStatusEntry
        {
            ChurchId = outcome.ChurchId,
            MembershipId = membership.Id,
            Status = membership.Status,
            EffectiveDate = outcome.IsApproved ? membership.JoinedDate : effectiveDate,
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}
