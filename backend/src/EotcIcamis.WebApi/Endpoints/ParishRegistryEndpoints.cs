using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.ParishRegistry.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static class ParishRegistryEndpoints
{
    public sealed record SaveHouseholdRequest(string HouseholdNumber, string Name, Guid? HeadOfHouseholdPersonId, string? Address, string? Phone);
    public sealed record SaveMembershipRequest(Guid PersonId, Guid? HouseholdId, string MemberNumber, MembershipStatus Status, DateOnly JoinedDate, DateOnly? EndedDate, string? Notes);
    public sealed record UpdateMembershipRequest(Guid? HouseholdId, string MemberNumber, string? Notes);
    public sealed record ChangeStatusRequest(MembershipStatus Status, DateOnly EffectiveDate);
    public sealed record HouseholdMemberRequest(Guid PersonId, HouseholdRelationship Relationship);
    public sealed record UnitTermRequest(Guid OrganizationUnitId, DateOnly StartDate);
    public sealed record EndTermRequest(DateOnly EndDate);
    public sealed record AddSacramentEntryRequest(string EntryNumber, SacramentType Type, Guid PersonId, Guid? RelatedPersonId, Guid? HouseholdId, DateOnly EventDate, string? Location, string? Officiant, Guid? CorrectsEntryId, string? CorrectionReason, string? Notes);

    private static IResult Invalid(string message) => Results.Problem(detail: message, statusCode: 400);
    private static bool ValidText(string? text, int max) => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= max;
    private static bool OptionalText(string? text, int max) => text is null || text.Length <= max;

    // All registry writes share the request transaction and serialize business checks.
    private static Task LockWrites(ParishRegistryDbContext db, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7146283501)", ct);

    public static IEndpointRouteBuilder MapParishRegistryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/parish-registry").WithTags("Parish Registry").RequireAuthorization();

        group.MapGet("/households", async (ParishRegistryDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Households.OrderBy(x => x.HouseholdNumber).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.View);
        group.MapPost("/households", async (SaveHouseholdRequest r, ParishRegistryDbContext db, IPersonDirectory people, CancellationToken ct) =>
        {
            if (!ValidText(r.HouseholdNumber, 50) || !ValidText(r.Name, 200) || !OptionalText(r.Address, 500) || !OptionalText(r.Phone, 50))
                return Invalid("Provide a valid household number and name.");
            await LockWrites(db, ct);
            if (r.HeadOfHouseholdPersonId is { } head && !await people.PersonExistsAsync(head, ct))
                return Invalid("The household head was not found.");
            if (await db.Households.AnyAsync(x => x.HouseholdNumber == r.HouseholdNumber.Trim(), ct))
                return Results.Conflict("Household number already exists.");
            var item = new Household { HouseholdNumber = r.HouseholdNumber.Trim(), Name = r.Name.Trim(), HeadOfHouseholdPersonId = r.HeadOfHouseholdPersonId, Address = r.Address?.Trim(), Phone = r.Phone?.Trim() };
            db.Households.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/parish-registry/households/{item.Id}", item);
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Create);
        group.MapPut("/households/{id:guid}", async (Guid id, SaveHouseholdRequest r, ParishRegistryDbContext db, IPersonDirectory people, CancellationToken ct) =>
        {
            if (!ValidText(r.HouseholdNumber, 50) || !ValidText(r.Name, 200) || !OptionalText(r.Address, 500) || !OptionalText(r.Phone, 50))
                return Invalid("Provide a valid household number and name.");
            await LockWrites(db, ct);
            var item = await db.Households.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (r.HeadOfHouseholdPersonId is { } head && !await people.PersonExistsAsync(head, ct)) return Invalid("The household head was not found.");
            if (await db.Households.AnyAsync(x => x.Id != id && x.HouseholdNumber == r.HouseholdNumber.Trim(), ct))
                return Results.Conflict("Household number already exists.");
            item.HouseholdNumber = r.HouseholdNumber.Trim(); item.Name = r.Name.Trim(); item.HeadOfHouseholdPersonId = r.HeadOfHouseholdPersonId;
            item.Address = r.Address?.Trim(); item.Phone = r.Phone?.Trim();
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Edit);

        group.MapGet("/households/{id:guid}/members", async (Guid id, ParishRegistryDbContext db, CancellationToken ct) =>
            Results.Ok(await db.HouseholdMembers.Where(x => x.HouseholdId == id).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.View);
        group.MapPost("/households/{id:guid}/members", async (Guid id, HouseholdMemberRequest r, ParishRegistryDbContext db, IPersonDirectory people, CancellationToken ct) =>
        {
            if (!Enum.IsDefined(r.Relationship)) return Invalid("Select a valid relationship.");
            await LockWrites(db, ct);
            if (!await db.Households.AnyAsync(x => x.Id == id && x.IsActive, ct) || !await people.PersonExistsAsync(r.PersonId, ct))
                return Invalid("Household or person not found.");
            if (await db.HouseholdMembers.AnyAsync(x => x.HouseholdId == id && x.PersonId == r.PersonId, ct))
                return Results.Conflict("This person is already in the household.");
            var item = new HouseholdMember { HouseholdId = id, PersonId = r.PersonId, Relationship = r.Relationship };
            db.HouseholdMembers.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/parish-registry/households/{id}/members/{item.Id}", item);
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Create);

        group.MapGet("/memberships", async (ParishRegistryDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Memberships.OrderBy(x => x.MemberNumber).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);
        group.MapPost("/memberships", async (SaveMembershipRequest r, ParishRegistryDbContext db, IPersonDirectory people, CancellationToken ct) =>
        {
            if (!ValidText(r.MemberNumber, 50) || !OptionalText(r.Notes, 2000) || r.JoinedDate == default || !Enum.IsDefined(r.Status)
                || (r.Status == MembershipStatus.Active ? r.EndedDate is not null : r.EndedDate is null || r.EndedDate < r.JoinedDate))
                return Invalid("Check the member number, status and registration dates.");
            await LockWrites(db, ct);
            if (!await people.PersonExistsAsync(r.PersonId, ct)) return Invalid("Person not found.");
            if (r.HouseholdId is { } household && !await db.Households.AnyAsync(x => x.Id == household && x.IsActive, ct))
                return Invalid("Household not found.");
            if (await db.Memberships.AnyAsync(x => x.MemberNumber == r.MemberNumber.Trim() ||
                (r.Status == MembershipStatus.Active && x.PersonId == r.PersonId && x.Status == MembershipStatus.Active), ct))
                return Results.Conflict("Member number or active registration already exists.");
            var item = new ParishMembership { PersonId = r.PersonId, HouseholdId = r.HouseholdId, MemberNumber = r.MemberNumber.Trim(), Status = r.Status, JoinedDate = r.JoinedDate, EndedDate = r.EndedDate, Notes = r.Notes?.Trim() };
            db.Memberships.Add(item);
            db.MembershipStatusEntries.Add(new MembershipStatusEntry { MembershipId = item.Id, Status = item.Status, EffectiveDate = item.Status == MembershipStatus.Active ? item.JoinedDate : item.EndedDate!.Value });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/parish-registry/memberships/{item.Id}", item);
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Create);
        group.MapPut("/memberships/{id:guid}", async (Guid id, UpdateMembershipRequest r, ParishRegistryDbContext db, CancellationToken ct) =>
        {
            if (!ValidText(r.MemberNumber, 50) || !OptionalText(r.Notes, 2000)) return Invalid("Invalid member information.");
            await LockWrites(db, ct);
            var item = await db.Memberships.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (r.HouseholdId is { } household && !await db.Households.AnyAsync(x => x.Id == household && x.IsActive, ct)) return Invalid("Household not found.");
            if (await db.Memberships.AnyAsync(x => x.Id != id && x.MemberNumber == r.MemberNumber.Trim(), ct)) return Results.Conflict("Member number already exists.");
            item.MemberNumber = r.MemberNumber.Trim(); item.HouseholdId = r.HouseholdId; item.Notes = r.Notes?.Trim();
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Edit);
        group.MapPut("/memberships/{id:guid}/status", async (Guid id, ChangeStatusRequest r, ParishRegistryDbContext db, CancellationToken ct) =>
        {
            if (!Enum.IsDefined(r.Status) || r.EffectiveDate == default) return Invalid("Valid status and effective date required.");
            await LockWrites(db, ct);
            var item = await db.Memberships.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status == r.Status) return Results.Conflict("The membership already has this status.");
            var lastDate = await db.MembershipStatusEntries.Where(x => x.MembershipId == id)
                .Select(x => (DateOnly?)x.EffectiveDate).MaxAsync(ct) ?? item.JoinedDate;
            if (r.EffectiveDate < lastDate || r.EffectiveDate < item.JoinedDate) return Invalid("Status date precedes the current history.");
            if (r.Status == MembershipStatus.Active && await db.Memberships.AnyAsync(x => x.Id != id && x.PersonId == item.PersonId && x.Status == MembershipStatus.Active, ct))
                return Results.Conflict("Another active registration exists.");
            item.Status = r.Status; item.EndedDate = r.Status == MembershipStatus.Active ? null : r.EffectiveDate;
            db.MembershipStatusEntries.Add(new MembershipStatusEntry { MembershipId = id, Status = r.Status, EffectiveDate = r.EffectiveDate });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Edit);
        group.MapGet("/memberships/{id:guid}/history", async (Guid id, ParishRegistryDbContext db, CancellationToken ct) =>
            Results.Ok(await db.MembershipStatusEntries.Where(x => x.MembershipId == id).OrderBy(x => x.EffectiveDate).ThenBy(x => x.CreatedAtUtc).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);

        group.MapGet("/memberships/{id:guid}/units", async (Guid id, ParishRegistryDbContext db, CancellationToken ct) =>
            Results.Ok(await db.MembershipUnitTerms.Where(x => x.MembershipId == id).OrderBy(x => x.StartDate).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);
        group.MapPost("/memberships/{id:guid}/units", async (Guid id, UnitTermRequest r, ParishRegistryDbContext db, IOrganizationDirectory units, ICurrentUser user, CancellationToken ct) =>
        {
            if (r.StartDate == default) return Invalid("Start date required.");
            await LockWrites(db, ct);
            if (!await db.Memberships.AnyAsync(x => x.Id == id && x.Status == MembershipStatus.Active, ct)) return Invalid("Active membership not found.");
            if (user.ChurchId is not { } church || !await units.UnitExistsAsync(church, r.OrganizationUnitId, ct)) return Invalid("Organization unit not found.");
            if (await db.MembershipUnitTerms.AnyAsync(x => x.MembershipId == id && x.OrganizationUnitId == r.OrganizationUnitId && (x.EndDate == null || x.EndDate >= r.StartDate), ct))
                return Results.Conflict("An overlapping association exists.");
            var item = new MembershipUnitTerm { MembershipId = id, OrganizationUnitId = r.OrganizationUnitId, StartDate = r.StartDate };
            db.MembershipUnitTerms.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/parish-registry/memberships/{id}/units/{item.Id}", item);
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Edit);
        group.MapPut("/memberships/{id:guid}/units/{termId:guid}/end", async (Guid id, Guid termId, EndTermRequest r, ParishRegistryDbContext db, CancellationToken ct) =>
        {
            await LockWrites(db, ct);
            var item = await db.MembershipUnitTerms.FirstOrDefaultAsync(x => x.Id == termId && x.MembershipId == id, ct);
            if (item is null) return Results.NotFound();
            if (item.EndDate is not null) return Results.Conflict("Association already ended.");
            if (r.EndDate < item.StartDate) return Invalid("End date precedes start date.");
            item.EndDate = r.EndDate;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Edit);

        group.MapGet("/sacraments", async (ParishRegistryDbContext db, CancellationToken ct) =>
            Results.Ok(await db.SacramentEntries.OrderByDescending(x => x.EventDate).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.View);
        group.MapPost("/sacraments", async (AddSacramentEntryRequest r, ParishRegistryDbContext db, IPersonDirectory people, CancellationToken ct) =>
        {
            if (!ValidText(r.EntryNumber, 50) || !Enum.IsDefined(r.Type) || r.EventDate == default || !OptionalText(r.Location, 300)
                || !OptionalText(r.Officiant, 200) || !OptionalText(r.CorrectionReason, 2000) || !OptionalText(r.Notes, 4000))
                return Invalid("Invalid register entry.");
            await LockWrites(db, ct);
            if (!await people.PersonExistsAsync(r.PersonId, ct) || (r.RelatedPersonId is { } person && !await people.PersonExistsAsync(person, ct)))
                return Invalid("Person not found.");
            if (r.HouseholdId is { } household && !await db.Households.AnyAsync(x => x.Id == household, ct)) return Invalid("Household not found.");
            if (r.CorrectsEntryId is { } original && (string.IsNullOrWhiteSpace(r.CorrectionReason) || !await db.SacramentEntries.AnyAsync(x => x.Id == original, ct)))
                return Invalid("A correction requires an existing entry and a reason.");
            if (await db.SacramentEntries.AnyAsync(x => x.EntryNumber == r.EntryNumber.Trim(), ct)) return Results.Conflict("Entry number already exists.");
            var item = new SacramentRegisterEntry { EntryNumber = r.EntryNumber.Trim(), Type = r.Type, PersonId = r.PersonId, RelatedPersonId = r.RelatedPersonId, HouseholdId = r.HouseholdId, EventDate = r.EventDate, Location = r.Location?.Trim(), Officiant = r.Officiant?.Trim(), CorrectsEntryId = r.CorrectsEntryId, CorrectionReason = r.CorrectionReason?.Trim(), Notes = r.Notes?.Trim() };
            db.SacramentEntries.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/parish-registry/sacraments/{item.Id}", item);
        }).RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Create);
        return app;
    }
}
