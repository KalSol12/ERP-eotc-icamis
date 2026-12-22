using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Governance.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Organization.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static class GovernanceEndpoints
{
    /// <summary>Fields used to create or update a governance policy.</summary>
    public sealed record SavePolicyRequest
    {
        [Required, StringLength(50)]
        public required string Code { get; init; }

        [Required, StringLength(300)]
        public required string Title { get; init; }

        [StringLength(300)]
        public string? TitleAm { get; init; }

        [StringLength(2000)]
        public string? Description { get; init; }

        [Range(1, int.MaxValue)]
        public int Version { get; init; } = 1;

        public DateOnly? EffectiveDate { get; init; }

        public DateOnly? ExpiryDate { get; init; }

        public Guid? SupersedesPolicyId { get; init; }

        [StringLength(2000)]
        public string? Notes { get; init; }
    }

    /// <summary>Policy data returned by Governance endpoints.</summary>
    public sealed record PolicyResponse(
        Guid Id,
        string Code,
        string Title,
        string? TitleAm,
        string? Description,
        int Version,
        DateOnly? EffectiveDate,
        DateOnly? ExpiryDate,
        PolicyStatus Status,
        Guid? SupersedesPolicyId,
        Guid? ApprovedByUserId,
        DateTimeOffset? ApprovedAtUtc,
        string? Notes);

    /// <summary>Fields used to create or update a council meeting.</summary>
    public sealed record SaveMeetingRequest
    {
        [Required, StringLength(50)]
        public required string Code { get; init; }

        [Required, StringLength(300)]
        public required string Title { get; init; }

        [StringLength(300)]
        public string? TitleAm { get; init; }

        public DateOnly MeetingDate { get; init; }

        public TimeOnly? StartTime { get; init; }

        public TimeOnly? EndTime { get; init; }

        [StringLength(300)]
        public string? Location { get; init; }

        [StringLength(300)]
        public string? LocationAm { get; init; }

        public MeetingStatus Status { get; init; }

        public Guid? OrganizationUnitId { get; init; }

        public Guid? CommitteeId { get; init; }

        public Guid? CalledByPersonId { get; init; }

        [StringLength(5000)]
        public string? Agenda { get; init; }

        [StringLength(10000)]
        public string? Minutes { get; init; }
    }

    /// <summary>Meeting data returned by Governance endpoints.</summary>
    public sealed record MeetingResponse(
        Guid Id,
        string Code,
        string Title,
        string? TitleAm,
        DateOnly MeetingDate,
        TimeOnly? StartTime,
        TimeOnly? EndTime,
        string? Location,
        string? LocationAm,
        MeetingStatus Status,
        Guid? OrganizationUnitId,
        Guid? CommitteeId,
        Guid? CalledByPersonId,
        string? Agenda,
        string? Minutes,
        int DecisionCount);

    /// <summary>Fields used to create or update a meeting decision.</summary>
    public sealed record SaveDecisionRequest
    {
        [Required, StringLength(50)]
        public required string Code { get; init; }

        [Required, StringLength(300)]
        public required string Title { get; init; }

        [StringLength(300)]
        public string? TitleAm { get; init; }

        [Range(1, int.MaxValue)]
        public int Sequence { get; init; }

        [StringLength(2000)]
        public string? Description { get; init; }

        [Required, StringLength(10000)]
        public required string DecisionText { get; init; }

        public VotingResult VotingResult { get; init; }

        [Range(0, int.MaxValue)]
        public int VotesInFavor { get; init; }

        [Range(0, int.MaxValue)]
        public int VotesAgainst { get; init; }

        [Range(0, int.MaxValue)]
        public int Abstentions { get; init; }

        public Guid? ProposedByPersonId { get; init; }

        public Guid? SecondedByPersonId { get; init; }

        public bool RequiresAction { get; init; }

        public Guid? ActionAssignedToPersonId { get; init; }

        public DateOnly? ActionDueDate { get; init; }

        public bool ActionCompleted { get; init; }
    }

    /// <summary>Meeting decision data returned by Governance endpoints.</summary>
    public sealed record DecisionResponse(
        Guid Id,
        string Code,
        string Title,
        string? TitleAm,
        Guid BoardMeetingId,
        int Sequence,
        string? Description,
        string DecisionText,
        VotingResult VotingResult,
        int VotesInFavor,
        int VotesAgainst,
        int Abstentions,
        Guid? ProposedByPersonId,
        Guid? SecondedByPersonId,
        bool RequiresAction,
        Guid? ActionAssignedToPersonId,
        DateOnly? ActionDueDate,
        bool ActionCompleted);

    /// <summary>Fields used to create or update a compliance record.</summary>
    public sealed record SaveComplianceRequest
    {
        [Required, StringLength(50)]
        public required string Code { get; init; }

        [Required, StringLength(300)]
        public required string Title { get; init; }

        [StringLength(300)]
        public string? TitleAm { get; init; }

        [Required, StringLength(500)]
        public required string Requirement { get; init; }

        [StringLength(2000)]
        public string? Description { get; init; }

        public Guid? PolicyId { get; init; }

        public Guid? OrganizationUnitId { get; init; }

        public ComplianceStatus Status { get; init; }

        public DateOnly DueDate { get; init; }

        public DateOnly? CompliedDate { get; init; }

        public Guid? ResponsiblePersonId { get; init; }

        [StringLength(5000)]
        public string? Evidence { get; init; }

        [StringLength(2000)]
        public string? Notes { get; init; }

        [StringLength(50)]
        public string? RecurrenceFrequency { get; init; }

        public DateOnly? NextDueDate { get; init; }
    }

    /// <summary>Compliance data returned by Governance endpoints.</summary>
    public sealed record ComplianceResponse(
        Guid Id,
        string Code,
        string Title,
        string? TitleAm,
        string Requirement,
        string? Description,
        Guid? PolicyId,
        Guid? OrganizationUnitId,
        ComplianceStatus Status,
        DateOnly DueDate,
        DateOnly? CompliedDate,
        Guid? ResponsiblePersonId,
        Guid? VerifiedByPersonId,
        DateTimeOffset? VerifiedAtUtc,
        string? Evidence,
        string? Notes,
        string? RecurrenceFrequency,
        DateOnly? NextDueDate);

    /// <summary>Fields used to create or update a correspondence entry.</summary>
    public sealed record SaveCorrespondenceRequest
    {
        [Required, StringLength(50)]
        public required string ReferenceNumber { get; init; }

        public CorrespondenceDirection Direction { get; init; }

        [Required, StringLength(300)]
        public required string Subject { get; init; }

        [StringLength(300)]
        public string? Sender { get; init; }

        [StringLength(300)]
        public string? Recipient { get; init; }

        public DateOnly CorrespondenceDate { get; init; }

        public CorrespondenceStatus Status { get; init; }

        public Guid? OrganizationUnitId { get; init; }

        public Guid? AssignedToPersonId { get; init; }

        [StringLength(2000)]
        public string? Summary { get; init; }

        [StringLength(500)]
        public string? DocumentReference { get; init; }
    }

    /// <summary>Correspondence data returned by Governance endpoints.</summary>
    public sealed record CorrespondenceResponse(
        Guid Id,
        string ReferenceNumber,
        CorrespondenceDirection Direction,
        string Subject,
        string? Sender,
        string? Recipient,
        DateOnly CorrespondenceDate,
        CorrespondenceStatus Status,
        Guid? OrganizationUnitId,
        Guid? AssignedToPersonId,
        string? Summary,
        string? DocumentReference);

    /// <summary>Fields used to create or update a governance record.</summary>
    public sealed record SaveGovernanceRecordRequest
    {
        [Required, StringLength(50)]
        public required string Code { get; init; }

        [Required, StringLength(300)]
        public required string Title { get; init; }

        [Required, StringLength(100)]
        public required string RecordType { get; init; }

        public DateOnly RecordDate { get; init; }

        public Guid? OrganizationUnitId { get; init; }

        [StringLength(2000)]
        public string? Description { get; init; }

        [StringLength(500)]
        public string? StorageReference { get; init; }

        public DateOnly? RetentionUntilDate { get; init; }
    }

    /// <summary>Governance record data returned by Governance endpoints.</summary>
    public sealed record GovernanceRecordResponse(
        Guid Id,
        string Code,
        string Title,
        string RecordType,
        DateOnly RecordDate,
        Guid? OrganizationUnitId,
        string? Description,
        string? StorageReference,
        DateOnly? RetentionUntilDate);

    public static IEndpointRouteBuilder MapGovernanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/governance")
            .WithTags("Governance")
            .RequireAuthorization();

        group.MapGet("/councils", async (OrganizationDbContext organization, CancellationToken ct) =>
                Results.Ok(await organization.Committees
                    .Where(item => item.IsActive)
                    .OrderBy(item => item.Name)
                    .Select(item => new { item.Id, item.Code, item.Name, item.NameAm, item.OrganizationUnitId })
                    .ToListAsync(ct)))
            .RequirePermission(WellKnownPages.Committees, PermissionAction.View)
            .WithSummary("List councils represented by the Organization module's committees.");

        MapPolicies(group);
        MapMeetings(group);
        MapDecisions(group);
        MapCompliance(group);
        MapCorrespondence(group);
        MapRecords(group);

        return app;
    }

    private static void MapPolicies(RouteGroupBuilder group)
    {
        group.MapGet("/policies", async (GovernanceDbContext db, CancellationToken ct) =>
                Results.Ok(await db.Policies
                    .Where(item => item.IsActive)
                    .OrderBy(item => item.Code)
                    .Select(item => ToResponse(item))
                    .ToListAsync(ct)))
            .RequirePermission(WellKnownPages.GovernancePolicies, PermissionAction.View)
            .WithSummary("List governance policies.");

        group.MapPost("/policies", async (
                SavePolicyRequest request,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                if (request.EffectiveDate is { } effectiveDate
                    && request.ExpiryDate is { } expiryDate
                    && expiryDate < effectiveDate)
                {
                    return Invalid("The policy expiry date cannot be before its effective date.");
                }
                if (await db.Policies.AnyAsync(item => item.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }

                if (request.SupersedesPolicyId is { } previousId
                    && !await db.Policies.AnyAsync(item => item.Id == previousId && item.IsActive, ct))
                {
                    return Invalid("The superseded policy must exist in this church.");
                }

                var item = new Policy();
                Apply(item, request);
                db.Policies.Add(item);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Created", "Policy", item.Id, ToResponse(item), ct);
                return Results.Created($"/api/governance/policies/{item.Id}", ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernancePolicies, PermissionAction.Create)
            .WithSummary("Create a governance policy.");

        group.MapPut("/policies/{id:guid}", async (
                Guid id,
                SavePolicyRequest request,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Policies.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (request.EffectiveDate is { } effectiveDate
                    && request.ExpiryDate is { } expiryDate
                    && expiryDate < effectiveDate)
                {
                    return Invalid("The policy expiry date cannot be before its effective date.");
                }
                if (item.Status is PolicyStatus.Approved or PolicyStatus.Superseded or PolicyStatus.Archived)
                {
                    return Results.Conflict();
                }
                if (request.SupersedesPolicyId == id)
                {
                    return Invalid("A policy cannot supersede itself.");
                }
                if (await db.Policies.AnyAsync(value => value.Id != id && value.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }
                if (request.SupersedesPolicyId is { } previousId
                    && !await db.Policies.AnyAsync(value => value.Id == previousId && value.IsActive, ct))
                {
                    return Invalid("The superseded policy must exist in this church.");
                }

                var before = ToResponse(item);
                Apply(item, request);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Updated", "Policy", item.Id, new { before, after = ToResponse(item) }, ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernancePolicies, PermissionAction.Edit)
            .WithSummary("Update a draft or pending policy.");

        group.MapPost("/policies/{id:guid}/submit", async (
                Guid id,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Policies.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (item.Status != PolicyStatus.Draft) return Results.Conflict();

                item.Status = PolicyStatus.PendingApproval;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "SubmittedForApproval", "Policy", item.Id, ToResponse(item), ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernancePolicies, PermissionAction.Edit)
            .WithSummary("Submit a draft policy for approval.");

        group.MapPost("/policies/{id:guid}/approve", async (
                Guid id,
                GovernanceDbContext db,
                ICurrentUser currentUser,
                IClock clock,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Policies.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (item.Status != PolicyStatus.PendingApproval) return Results.Conflict();

                item.Status = PolicyStatus.Approved;
                item.ApprovedByUserId = currentUser.UserId;
                item.ApprovedAtUtc = clock.UtcNow;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Approved", "Policy", item.Id, ToResponse(item), ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernancePolicies, PermissionAction.Approve)
            .WithSummary("Approve a policy submitted for approval.");

        group.MapDelete("/policies/{id:guid}", async (
                Guid id,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Policies.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (item.Status == PolicyStatus.Approved) return Results.Conflict();

                item.IsActive = false;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Archived", "Policy", item.Id, ToResponse(item), ct);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.GovernancePolicies, PermissionAction.Delete)
            .WithSummary("Archive an unapproved policy.");
    }

    private static void MapMeetings(RouteGroupBuilder group)
    {
        group.MapGet("/meetings", async (GovernanceDbContext db, CancellationToken ct) =>
                Results.Ok(await db.BoardMeetings
                    .Where(item => item.IsActive)
                    .OrderByDescending(item => item.MeetingDate)
                    .Select(item => ToResponse(item))
                    .ToListAsync(ct)))
            .RequirePermission(WellKnownPages.GovernanceMeetings, PermissionAction.View)
            .WithSummary("List council meetings.");

        group.MapPost("/meetings", async (
                SaveMeetingRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IdentityDbContext identity,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var invalid = await ValidateMeetingReferencesAsync(request, organization, identity, ct);
                if (invalid is not null) return invalid;
                if (request.StartTime is { } start && request.EndTime is { } end && end <= start)
                {
                    return Invalid("The meeting end time must be after its start time.");
                }
                if (await db.BoardMeetings.AnyAsync(item => item.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }

                var item = new BoardMeeting();
                Apply(item, request);
                db.BoardMeetings.Add(item);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Created", "BoardMeeting", item.Id, ToResponse(item), ct);
                return Results.Created($"/api/governance/meetings/{item.Id}", ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceMeetings, PermissionAction.Create)
            .WithSummary("Schedule a council meeting.");

        group.MapPut("/meetings/{id:guid}", async (
                Guid id,
                SaveMeetingRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IdentityDbContext identity,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.BoardMeetings.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                var invalid = await ValidateMeetingReferencesAsync(request, organization, identity, ct);
                if (invalid is not null) return invalid;
                if (request.StartTime is { } start && request.EndTime is { } end && end <= start)
                {
                    return Invalid("The meeting end time must be after its start time.");
                }
                if (await db.BoardMeetings.AnyAsync(value => value.Id != id && value.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }

                var before = ToResponse(item);
                Apply(item, request);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Updated", "BoardMeeting", item.Id, new { before, after = ToResponse(item) }, ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceMeetings, PermissionAction.Edit)
            .WithSummary("Update a council meeting.");

        group.MapDelete("/meetings/{id:guid}", async (
                Guid id,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.BoardMeetings.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (await db.MeetingDecisions.AnyAsync(decision => decision.BoardMeetingId == id, ct))
                {
                    return Results.Conflict();
                }

                item.IsActive = false;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Cancelled", "BoardMeeting", item.Id, ToResponse(item), ct);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.GovernanceMeetings, PermissionAction.Delete)
            .WithSummary("Cancel a meeting that has no recorded decisions.");
    }

    private static void MapDecisions(RouteGroupBuilder group)
    {
        group.MapGet("/meetings/{meetingId:guid}/decisions", async (
                Guid meetingId,
                GovernanceDbContext db,
                CancellationToken ct) =>
            {
                if (!await db.BoardMeetings.AnyAsync(item => item.Id == meetingId && item.IsActive, ct))
                {
                    return Results.NotFound();
                }

                return Results.Ok(await db.MeetingDecisions
                    .Where(item => item.BoardMeetingId == meetingId && item.IsActive)
                    .OrderBy(item => item.Sequence)
                    .Select(item => ToResponse(item))
                    .ToListAsync(ct));
            })
            .RequirePermission(WellKnownPages.GovernanceDecisions, PermissionAction.View)
            .WithSummary("List decisions recorded for a meeting.");

        group.MapPost("/meetings/{meetingId:guid}/decisions", async (
                Guid meetingId,
                SaveDecisionRequest request,
                GovernanceDbContext db,
                IdentityDbContext identity,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var meeting = await db.BoardMeetings.FirstOrDefaultAsync(
                    item => item.Id == meetingId && item.IsActive, ct);
                if (meeting is null) return Results.NotFound();
                if (await db.MeetingDecisions.AnyAsync(
                        item => item.BoardMeetingId == meetingId && item.Sequence == request.Sequence, ct))
                {
                    return Results.Conflict();
                }
                var invalid = await ValidatePersonReferencesAsync(
                    identity, ct, request.ProposedByPersonId, request.SecondedByPersonId,
                    request.ActionAssignedToPersonId);
                if (invalid is not null) return invalid;

                var item = new MeetingDecision { BoardMeetingId = meetingId };
                Apply(item, request);
                db.MeetingDecisions.Add(item);
                meeting.DecisionCount = await db.MeetingDecisions.CountAsync(
                    decision => decision.BoardMeetingId == meetingId && decision.IsActive, ct) + 1;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Created", "MeetingDecision", item.Id, ToResponse(item), ct);
                return Results.Created($"/api/governance/meetings/{meetingId}/decisions/{item.Id}", ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceDecisions, PermissionAction.Create)
            .WithSummary("Record a decision made at a meeting.");

        group.MapPut("/decisions/{id:guid}", async (
                Guid id,
                SaveDecisionRequest request,
                GovernanceDbContext db,
                IdentityDbContext identity,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.MeetingDecisions.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (await db.MeetingDecisions.AnyAsync(
                        value => value.Id != id && value.BoardMeetingId == item.BoardMeetingId && value.Sequence == request.Sequence, ct))
                {
                    return Results.Conflict();
                }
                var invalid = await ValidatePersonReferencesAsync(
                    identity, ct, request.ProposedByPersonId, request.SecondedByPersonId,
                    request.ActionAssignedToPersonId);
                if (invalid is not null) return invalid;

                var before = ToResponse(item);
                Apply(item, request);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Updated", "MeetingDecision", item.Id, new { before, after = ToResponse(item) }, ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceDecisions, PermissionAction.Edit)
            .WithSummary("Update a recorded meeting decision.");

        group.MapDelete("/decisions/{id:guid}", async (
                Guid id,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.MeetingDecisions.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                item.IsActive = false;
                var meeting = await db.BoardMeetings.FirstOrDefaultAsync(
                    value => value.Id == item.BoardMeetingId && value.IsActive, ct);
                if (meeting is not null)
                {
                    meeting.DecisionCount = await db.MeetingDecisions.CountAsync(
                        decision => decision.BoardMeetingId == meeting.Id && decision.IsActive, ct);
                }
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Archived", "MeetingDecision", item.Id, ToResponse(item), ct);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.GovernanceDecisions, PermissionAction.Delete)
            .WithSummary("Archive a meeting decision.");
    }

    private static void MapCompliance(RouteGroupBuilder group)
    {
        group.MapGet("/compliance", async (GovernanceDbContext db, CancellationToken ct) =>
                Results.Ok(await db.ComplianceRecords
                    .Where(item => item.IsActive)
                    .OrderBy(item => item.DueDate)
                    .Select(item => ToResponse(item))
                    .ToListAsync(ct)))
            .RequirePermission(WellKnownPages.GovernanceCompliance, PermissionAction.View)
            .WithSummary("List governance compliance requirements.");

        group.MapPost("/compliance", async (
                SaveComplianceRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IdentityDbContext identity,
                IAuditLog audit,
                IClock clock,
                ICurrentUser currentUser,
                CancellationToken ct) =>
            {
                if (await db.ComplianceRecords.AnyAsync(item => item.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }
                if (request.PolicyId is { } policyId
                    && !await db.Policies.AnyAsync(item => item.Id == policyId && item.IsActive, ct))
                {
                    return Invalid("The referenced policy must exist in this church.");
                }
                if (request.NextDueDate is { } nextDate && nextDate <= request.DueDate)
                {
                    return Invalid("The next due date must be after the current due date.");
                }
                if (request.DueDate == default)
                {
                    return Invalid("A due date is required.");
                }
                var invalid = await ValidateOrganizationUnitReferenceAsync(
                    request.OrganizationUnitId, organization, ct)
                    ?? await ValidatePersonReferencesAsync(identity, ct, request.ResponsiblePersonId);
                if (invalid is not null) return invalid;

                var item = new ComplianceRecord();
                Apply(item, request);
                if (item.Status == ComplianceStatus.Compliant)
                {
                    item.CompliedDate ??= DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
                    item.VerifiedAtUtc = clock.UtcNow;
                    item.VerifiedByPersonId = await ResolveCurrentPersonIdAsync(currentUser, identity, ct);
                }
                db.ComplianceRecords.Add(item);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Created", "ComplianceRecord", item.Id, ToResponse(item), ct);
                return Results.Created($"/api/governance/compliance/{item.Id}", ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceCompliance, PermissionAction.Create)
            .WithSummary("Register a compliance requirement.");

        group.MapPut("/compliance/{id:guid}", async (
                Guid id,
                SaveComplianceRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IAuditLog audit,
                IClock clock,
                ICurrentUser currentUser,
                IdentityDbContext identity,
                CancellationToken ct) =>
            {
                var item = await db.ComplianceRecords.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (await db.ComplianceRecords.AnyAsync(value => value.Id != id && value.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }
                if (request.PolicyId is { } policyId
                    && !await db.Policies.AnyAsync(value => value.Id == policyId && value.IsActive, ct))
                {
                    return Invalid("The referenced policy must exist in this church.");
                }
                if (request.NextDueDate is { } nextDate && nextDate <= request.DueDate)
                {
                    return Invalid("The next due date must be after the current due date.");
                }
                if (request.DueDate == default)
                {
                    return Invalid("A due date is required.");
                }
                var invalid = await ValidateOrganizationUnitReferenceAsync(
                    request.OrganizationUnitId, organization, ct)
                    ?? await ValidatePersonReferencesAsync(identity, ct, request.ResponsiblePersonId);
                if (invalid is not null) return invalid;

                var before = ToResponse(item);
                Apply(item, request);
                if (item.Status == ComplianceStatus.Compliant)
                {
                    item.CompliedDate ??= before.CompliedDate ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
                    if (before.Status != ComplianceStatus.Compliant || item.VerifiedAtUtc is null)
                    {
                        item.VerifiedAtUtc = clock.UtcNow;
                        item.VerifiedByPersonId = await ResolveCurrentPersonIdAsync(currentUser, identity, ct);
                    }
                }
                else if (item.Status != ComplianceStatus.Compliant)
                {
                    item.CompliedDate = null;
                    item.VerifiedAtUtc = null;
                    item.VerifiedByPersonId = null;
                }
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Updated", "ComplianceRecord", item.Id, new { before, after = ToResponse(item) }, ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceCompliance, PermissionAction.Edit)
            .WithSummary("Update a compliance record.");

        group.MapDelete("/compliance/{id:guid}", async (
                Guid id,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.ComplianceRecords.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();

                item.IsActive = false;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Archived", "ComplianceRecord", item.Id, ToResponse(item), ct);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.GovernanceCompliance, PermissionAction.Delete)
            .WithSummary("Archive a compliance record.");
    }

    private static void MapCorrespondence(RouteGroupBuilder group)
    {
        group.MapGet("/correspondence", async (GovernanceDbContext db, CancellationToken ct) =>
                Results.Ok(await db.Correspondence
                    .Where(item => item.IsActive)
                    .OrderByDescending(item => item.CorrespondenceDate)
                    .Select(item => ToResponse(item))
                    .ToListAsync(ct)))
            .RequirePermission(WellKnownPages.GovernanceCorrespondence, PermissionAction.View)
            .WithSummary("List church correspondence.");

        group.MapPost("/correspondence", async (
                SaveCorrespondenceRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IdentityDbContext identity,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                if (await db.Correspondence.AnyAsync(item => item.ReferenceNumber == request.ReferenceNumber, ct))
                {
                    return Results.Conflict();
                }
                if (request.CorrespondenceDate == default)
                {
                    return Invalid("A correspondence date is required.");
                }
                var invalid = await ValidateOrganizationUnitReferenceAsync(
                    request.OrganizationUnitId, organization, ct)
                    ?? await ValidatePersonReferencesAsync(identity, ct, request.AssignedToPersonId);
                if (invalid is not null) return invalid;

                var item = new Correspondence();
                Apply(item, request);
                db.Correspondence.Add(item);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Created", "Correspondence", item.Id, ToResponse(item), ct);
                return Results.Created($"/api/governance/correspondence/{item.Id}", ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceCorrespondence, PermissionAction.Create)
            .WithSummary("Register incoming or outgoing correspondence.");

        group.MapPut("/correspondence/{id:guid}", async (
                Guid id,
                SaveCorrespondenceRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IdentityDbContext identity,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Correspondence.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (await db.Correspondence.AnyAsync(value => value.Id != id && value.ReferenceNumber == request.ReferenceNumber, ct))
                {
                    return Results.Conflict();
                }
                if (request.CorrespondenceDate == default)
                {
                    return Invalid("A correspondence date is required.");
                }
                var invalid = await ValidateOrganizationUnitReferenceAsync(
                    request.OrganizationUnitId, organization, ct)
                    ?? await ValidatePersonReferencesAsync(identity, ct, request.AssignedToPersonId);
                if (invalid is not null) return invalid;

                var before = ToResponse(item);
                Apply(item, request);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Updated", "Correspondence", item.Id, new { before, after = ToResponse(item) }, ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceCorrespondence, PermissionAction.Edit)
            .WithSummary("Update a correspondence entry.");

        group.MapDelete("/correspondence/{id:guid}", async (
                Guid id,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Correspondence.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                item.IsActive = false;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Archived", "Correspondence", item.Id, ToResponse(item), ct);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.GovernanceCorrespondence, PermissionAction.Delete)
            .WithSummary("Archive a correspondence entry.");
    }

    private static void MapRecords(RouteGroupBuilder group)
    {
        group.MapGet("/records", async (GovernanceDbContext db, CancellationToken ct) =>
                Results.Ok(await db.Records
                    .Where(item => item.IsActive)
                    .OrderByDescending(item => item.RecordDate)
                    .Select(item => ToResponse(item))
                    .ToListAsync(ct)))
            .RequirePermission(WellKnownPages.GovernanceRecords, PermissionAction.View)
            .WithSummary("List governance records.");

        group.MapPost("/records", async (
                SaveGovernanceRecordRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                if (await db.Records.AnyAsync(item => item.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }
                if (request.RetentionUntilDate is { } retention && retention < request.RecordDate)
                {
                    return Invalid("The retention end date cannot be before the record date.");
                }
                if (request.RecordDate == default)
                {
                    return Invalid("A record date is required.");
                }
                var invalid = await ValidateOrganizationUnitReferenceAsync(
                    request.OrganizationUnitId, organization, ct);
                if (invalid is not null) return invalid;

                var item = new GovernanceRecord();
                Apply(item, request);
                db.Records.Add(item);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Created", "GovernanceRecord", item.Id, ToResponse(item), ct);
                return Results.Created($"/api/governance/records/{item.Id}", ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceRecords, PermissionAction.Create)
            .WithSummary("Register a governance record and its document reference.");

        group.MapPut("/records/{id:guid}", async (
                Guid id,
                SaveGovernanceRecordRequest request,
                GovernanceDbContext db,
                OrganizationDbContext organization,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Records.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                if (await db.Records.AnyAsync(value => value.Id != id && value.Code == request.Code, ct))
                {
                    return Results.Conflict();
                }
                if (request.RetentionUntilDate is { } retention && retention < request.RecordDate)
                {
                    return Invalid("The retention end date cannot be before the record date.");
                }
                if (request.RecordDate == default)
                {
                    return Invalid("A record date is required.");
                }
                var invalid = await ValidateOrganizationUnitReferenceAsync(
                    request.OrganizationUnitId, organization, ct);
                if (invalid is not null) return invalid;

                var before = ToResponse(item);
                Apply(item, request);
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Updated", "GovernanceRecord", item.Id, new { before, after = ToResponse(item) }, ct);
                return Results.Ok(ToResponse(item));
            })
            .RequirePermission(WellKnownPages.GovernanceRecords, PermissionAction.Edit)
            .WithSummary("Update a governance record.");

        group.MapDelete("/records/{id:guid}", async (
                Guid id,
                GovernanceDbContext db,
                IAuditLog audit,
                CancellationToken ct) =>
            {
                var item = await db.Records.FirstOrDefaultAsync(value => value.Id == id && value.IsActive, ct);
                if (item is null) return Results.NotFound();
                item.IsActive = false;
                await db.SaveChangesAsync(ct);
                await WriteAuditAsync(audit, "Archived", "GovernanceRecord", item.Id, ToResponse(item), ct);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.GovernanceRecords, PermissionAction.Delete)
            .WithSummary("Archive a governance record.");
    }

    private static async Task<IResult?> ValidateMeetingReferencesAsync(
        SaveMeetingRequest request,
        OrganizationDbContext organization,
        IdentityDbContext identity,
        CancellationToken ct)
    {
        if (request.MeetingDate == default)
        {
            return Invalid("A meeting date is required.");
        }
        if (request.CommitteeId is { } committeeId
            && !await organization.Committees.AnyAsync(item => item.Id == committeeId && item.IsActive, ct))
        {
            return Invalid("The council must exist in this church.");
        }
        var invalid = await ValidateOrganizationUnitReferenceAsync(
            request.OrganizationUnitId, organization, ct)
            ?? await ValidatePersonReferencesAsync(identity, ct, request.CalledByPersonId);
        if (invalid is not null)
        {
            return invalid;
        }

        return null;
    }

    private static async Task<IResult?> ValidateOrganizationUnitReferenceAsync(
        Guid? organizationUnitId,
        OrganizationDbContext organization,
        CancellationToken ct)
    {
        if (organizationUnitId is { } id
            && !await organization.OrganizationUnits.AnyAsync(item => item.Id == id && item.IsActive, ct))
        {
            return Invalid("The organization unit must exist in this church.");
        }

        return null;
    }

    private static async Task<IResult?> ValidatePersonReferencesAsync(
        IdentityDbContext identity,
        CancellationToken ct,
        params Guid?[] personIds)
    {
        foreach (var personId in personIds)
        {
            if (personId is { } id
                && !await identity.People.AnyAsync(person => person.Id == id && person.IsActive, ct))
            {
                return Invalid("Every referenced person must be active in this church.");
            }
        }

        return null;
    }

    private static Task<Guid?> ResolveCurrentPersonIdAsync(
        ICurrentUser currentUser,
        IdentityDbContext identity,
        CancellationToken ct) =>
        currentUser.UserId is { } userId
            ? identity.UserChurchMemberships
                .Where(membership => membership.UserId == userId && membership.IsActive)
                .Select(membership => membership.PersonId)
                .FirstOrDefaultAsync(ct)
            : Task.FromResult<Guid?>(null);

    private static void Apply(Policy item, SavePolicyRequest request)
    {
        item.Code = request.Code.Trim();
        item.Title = request.Title.Trim();
        item.TitleAm = request.TitleAm?.Trim();
        item.Description = request.Description?.Trim();
        item.Version = request.Version;
        item.EffectiveDate = request.EffectiveDate;
        item.ExpiryDate = request.ExpiryDate;
        item.SupersedesPolicyId = request.SupersedesPolicyId;
        item.Notes = request.Notes?.Trim();
    }

    private static void Apply(BoardMeeting item, SaveMeetingRequest request)
    {
        item.Code = request.Code.Trim();
        item.Title = request.Title.Trim();
        item.TitleAm = request.TitleAm?.Trim();
        item.MeetingDate = request.MeetingDate;
        item.StartTime = request.StartTime;
        item.EndTime = request.EndTime;
        item.Location = request.Location?.Trim();
        item.LocationAm = request.LocationAm?.Trim();
        item.Status = request.Status;
        item.OrganizationUnitId = request.OrganizationUnitId;
        item.CommitteeId = request.CommitteeId;
        item.CalledByPersonId = request.CalledByPersonId;
        item.Agenda = request.Agenda?.Trim();
        item.Minutes = request.Minutes?.Trim();
    }

    private static void Apply(MeetingDecision item, SaveDecisionRequest request)
    {
        item.Code = request.Code.Trim();
        item.Title = request.Title.Trim();
        item.TitleAm = request.TitleAm?.Trim();
        item.Sequence = request.Sequence;
        item.Description = request.Description?.Trim();
        item.DecisionText = request.DecisionText.Trim();
        item.VotingResult = request.VotingResult;
        item.VotesInFavor = request.VotesInFavor;
        item.VotesAgainst = request.VotesAgainst;
        item.Abstentions = request.Abstentions;
        item.ProposedByPersonId = request.ProposedByPersonId;
        item.SecondedByPersonId = request.SecondedByPersonId;
        item.RequiresAction = request.RequiresAction;
        item.ActionAssignedToPersonId = request.ActionAssignedToPersonId;
        item.ActionDueDate = request.ActionDueDate;
        item.ActionCompleted = request.ActionCompleted;
    }

    private static void Apply(ComplianceRecord item, SaveComplianceRequest request)
    {
        item.Code = request.Code.Trim();
        item.Title = request.Title.Trim();
        item.TitleAm = request.TitleAm?.Trim();
        item.Requirement = request.Requirement.Trim();
        item.Description = request.Description?.Trim();
        item.PolicyId = request.PolicyId;
        item.OrganizationUnitId = request.OrganizationUnitId;
        item.Status = request.Status;
        item.DueDate = request.DueDate;
        item.CompliedDate = request.CompliedDate;
        item.ResponsiblePersonId = request.ResponsiblePersonId;
        item.Evidence = request.Evidence?.Trim();
        item.Notes = request.Notes?.Trim();
        item.RecurrenceFrequency = request.RecurrenceFrequency?.Trim();
        item.NextDueDate = request.NextDueDate;
    }

    private static void Apply(Correspondence item, SaveCorrespondenceRequest request)
    {
        item.ReferenceNumber = request.ReferenceNumber.Trim();
        item.Direction = request.Direction;
        item.Subject = request.Subject.Trim();
        item.Sender = request.Sender?.Trim();
        item.Recipient = request.Recipient?.Trim();
        item.CorrespondenceDate = request.CorrespondenceDate;
        item.Status = request.Status;
        item.OrganizationUnitId = request.OrganizationUnitId;
        item.AssignedToPersonId = request.AssignedToPersonId;
        item.Summary = request.Summary?.Trim();
        item.DocumentReference = request.DocumentReference?.Trim();
    }

    private static void Apply(GovernanceRecord item, SaveGovernanceRecordRequest request)
    {
        item.Code = request.Code.Trim();
        item.Title = request.Title.Trim();
        item.RecordType = request.RecordType.Trim();
        item.RecordDate = request.RecordDate;
        item.OrganizationUnitId = request.OrganizationUnitId;
        item.Description = request.Description?.Trim();
        item.StorageReference = request.StorageReference?.Trim();
        item.RetentionUntilDate = request.RetentionUntilDate;
    }

    private static PolicyResponse ToResponse(Policy item) => new(
        item.Id, item.Code, item.Title, item.TitleAm, item.Description, item.Version, item.EffectiveDate, item.ExpiryDate,
        item.Status, item.SupersedesPolicyId, item.ApprovedByUserId, item.ApprovedAtUtc, item.Notes);

    private static MeetingResponse ToResponse(BoardMeeting item) => new(
        item.Id, item.Code, item.Title, item.TitleAm, item.MeetingDate, item.StartTime, item.EndTime,
        item.Location, item.LocationAm, item.Status, item.OrganizationUnitId, item.CommitteeId, item.CalledByPersonId,
        item.Agenda, item.Minutes, item.DecisionCount);

    private static DecisionResponse ToResponse(MeetingDecision item) => new(
        item.Id, item.Code, item.Title, item.TitleAm, item.BoardMeetingId, item.Sequence, item.Description, item.DecisionText,
        item.VotingResult, item.VotesInFavor, item.VotesAgainst, item.Abstentions, item.ProposedByPersonId,
        item.SecondedByPersonId, item.RequiresAction, item.ActionAssignedToPersonId, item.ActionDueDate, item.ActionCompleted);

    private static ComplianceResponse ToResponse(ComplianceRecord item) => new(
        item.Id, item.Code, item.Title, item.TitleAm, item.Requirement, item.Description, item.PolicyId,
        item.OrganizationUnitId, item.Status, item.DueDate, item.CompliedDate, item.ResponsiblePersonId,
        item.VerifiedByPersonId, item.VerifiedAtUtc, item.Evidence, item.Notes, item.RecurrenceFrequency, item.NextDueDate);

    private static CorrespondenceResponse ToResponse(Correspondence item) => new(
        item.Id, item.ReferenceNumber, item.Direction, item.Subject, item.Sender, item.Recipient, item.CorrespondenceDate,
        item.Status, item.OrganizationUnitId, item.AssignedToPersonId, item.Summary, item.DocumentReference);

    private static GovernanceRecordResponse ToResponse(GovernanceRecord item) => new(
        item.Id, item.Code, item.Title, item.RecordType, item.RecordDate, item.OrganizationUnitId, item.Description,
        item.StorageReference, item.RetentionUntilDate);

    private static IResult Invalid(string detail) =>
        Results.Problem(title: "validation", detail: detail, statusCode: StatusCodes.Status400BadRequest);

    private static Task WriteAuditAsync<T>(
        IAuditLog audit,
        string action,
        string entityName,
        Guid entityId,
        T value,
        CancellationToken ct) =>
        audit.WriteAsync(new AuditRecord(
            action,
            entityName,
            entityId.ToString(),
            null,
            null,
            null,
            null,
            JsonSerializer.Serialize(value)), ct);
}
