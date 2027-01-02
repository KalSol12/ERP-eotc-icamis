using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.ParishRegistry.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static class ParishRegistryEndpoints
{
    public sealed record SaveHouseholdRequest(
        string? HouseholdNumber,
        string Name,
        Guid? HeadOfHouseholdPersonId,
        string? Address,
        string? Phone,
        string? City = null,
        string? SubCity = null,
        string? Kebele = null);

    public sealed record NewPersonInput(string FullName, string? Gender, string? Phone, string NationalId, DateOnly? DateOfBirth = null);

    public sealed record SaveMembershipRequest(
        Guid? PersonId,
        Guid? HouseholdId,
        string? MemberNumber,
        MembershipStatus Status,
        DateOnly JoinedDate,
        DateOnly? EndedDate,
        string? Notes,
        DualDateInput? JoinedDateInput = null,
        DualDateInput? EndedDateInput = null,
        NewPersonInput? NewPerson = null,
        MemberProfileInput? Profile = null,
        HouseholdRelationship? HouseholdRelationship = null);

    public sealed record UpdateMembershipRequest(Guid? HouseholdId, string MemberNumber, string? Notes);
    public sealed record ChangeStatusRequest(MembershipStatus Status, DateOnly EffectiveDate, DualDateInput? EffectiveDateInput = null, string? Reason = null);
    public sealed record HouseholdMemberRequest(Guid PersonId, HouseholdRelationship Relationship);
    public sealed record UnitTermRequest(Guid OrganizationUnitId, DateOnly StartDate);
    public sealed record EndTermRequest(DateOnly EndDate);

    public sealed record AddSacramentEntryRequest(
        string? EntryNumber,
        SacramentType Type,
        Guid? PersonId,
        Guid? RelatedPersonId,
        Guid? HouseholdId,
        DateOnly EventDate,
        string? Location,
        string? Officiant,
        Guid? CorrectsEntryId,
        string? CorrectionReason,
        string? Notes,
        DualDateInput? EventDateInput = null,
        string? ChristianName = null,
        Guid? ConfessorPersonId = null,
        string? ConfessorName = null,
        string? ContactPhone = null,
        string? LegacySerialNumber = null,
        BaptismDetailRequest? BaptismDetail = null,
        ConvertBaptismDetailRequest? ConvertBaptismDetail = null,
        MarriageDetailRequest? MarriageDetail = null,
        DeathBurialDetailRequest? DeathBurialDetail = null,
        NewPersonInput? NewPerson = null);

    private static IResult Invalid(string message) => Results.Problem(detail: message, statusCode: 400);
    private static bool ValidText(string? text, int max) => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= max;
    private static bool OptionalText(string? text, int max) => text is null || text.Length <= max;

    // All registry writes share the request transaction and serialize business checks.
    private static Task LockWrites(ParishRegistryDbContext db, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7146283501)", ct);

    // A registry person reference is validated against the registry's own people, not Identity.
    private static Task<bool> PersonExistsAsync(ParishRegistryDbContext db, Guid personId, CancellationToken ct) =>
        db.People.AnyAsync(person => person.Id == personId, ct);

    // Household endpoints also accept people created by the workspace member registration endpoint in identity.people.
    private static async Task<bool> PersonExistsAsync(
        ParishRegistryDbContext db, IdentityDbContext identityDb, Guid personId, CancellationToken ct) =>
        await db.People.AnyAsync(person => person.Id == personId, ct)
        || await identityDb.People.AnyAsync(person => person.Id == personId, ct);

    // The household picked on the registration form keeps the household roster in step: the membership and the
    // family-member row are two views of the same link, so they are written together (one household per person).
    private static async Task SyncHouseholdMembershipAsync(
        ParishRegistryDbContext db, Guid personId, Guid? householdId, HouseholdRelationship? relationship, CancellationToken ct)
    {
        var link = await db.HouseholdMembers.FirstOrDefaultAsync(x => x.PersonId == personId, ct);
        if (householdId is not { } target)
        {
            if (link is not null) db.HouseholdMembers.Remove(link);
            return;
        }
        if (link is null)
        {
            db.HouseholdMembers.Add(new HouseholdMember
            {
                HouseholdId = target,
                PersonId = personId,
                Relationship = relationship ?? HouseholdRelationship.Other,
            });
            return;
        }
        link.HouseholdId = target;
        if (relationship is { } rel) link.Relationship = rel;
    }

    public static IEndpointRouteBuilder MapParishRegistryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/parish-registry").WithTags("Parish Registry").RequireAuthorization();

        group.MapGet("/households", async (ParishRegistryDbContext db, IdentityDbContext identityDb, CancellationToken ct) =>
        {
            var counts = await db.HouseholdMembers
                .GroupBy(m => m.HouseholdId)
                .Select(g => new { HouseholdId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.HouseholdId, x => x.Count, ct);

            var households = await db.Households.OrderBy(x => x.HouseholdNumber).ToListAsync(ct);
            // Resolve head names inside the registry module so households do not need Identity's people permission.
            var headIds = households
                .Where(h => h.HeadOfHouseholdPersonId is not null)
                .Select(h => h.HeadOfHouseholdPersonId!.Value)
                .Distinct()
                .ToList();
            var headNames = headIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await identityDb.People
                    .Where(p => headIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.FullName })
                    .ToDictionaryAsync(p => p.Id, p => p.FullName, ct);

            return Results.Ok(households.Select(h => new HouseholdResponse(
                h.Id, h.HouseholdNumber, h.Name, h.HeadOfHouseholdPersonId,
                h.Address, h.City, h.SubCity, h.Kebele, h.Phone, h.IsActive,
                counts.GetValueOrDefault(h.Id, 0),
                h.HeadOfHouseholdPersonId is { } headId ? headNames.GetValueOrDefault(headId) : null)));
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.View);

        group.MapPost("/households", async (
            SaveHouseholdRequest r,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!ValidText(r.Name, 200) || !OptionalText(r.Address, 500) || !OptionalText(r.Phone, 50)
                || !OptionalText(r.City, 100) || !OptionalText(r.SubCity, 100) || !OptionalText(r.Kebele, 100))
                return Invalid("Provide a valid household name and address details.");

            await LockWrites(db, ct);
            if (r.HeadOfHouseholdPersonId is { } head && !await PersonExistsAsync(db, identityDb, head, ct))
                return Invalid("The household head was not found.");

            var number = string.IsNullOrWhiteSpace(r.HouseholdNumber) ? null : r.HouseholdNumber.Trim();
            if (number is null)
            {
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(
                    churchId, ParishDocumentTypes.Household, DateOnly.FromDateTime(DateTime.UtcNow), platformDb, sequences,
                    async number => await db.Households.AnyAsync(x => x.HouseholdNumber == number, ct), ct);
                if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                number = numRes.Number!;
            }
            else if (number.Length > 50)
            {
                return Invalid("Household number must be at most 50 characters.");
            }
            else if (await db.Households.AnyAsync(x => x.HouseholdNumber == number, ct))
            {
                return Results.Conflict("Household number already exists.");
            }

            var item = new Household
            {
                HouseholdNumber = number,
                Name = r.Name.Trim(),
                HeadOfHouseholdPersonId = r.HeadOfHouseholdPersonId,
                Address = r.Address?.Trim(),
                City = r.City?.Trim(),
                SubCity = r.SubCity?.Trim(),
                Kebele = r.Kebele?.Trim(),
                Phone = r.Phone?.Trim(),
            };
            db.Households.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/parish-registry/households/{item.Id}", item);
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Create);

        group.MapPut("/households/{id:guid}", async (Guid id, SaveHouseholdRequest r, ParishRegistryDbContext db, IdentityDbContext identityDb, CancellationToken ct) =>
        {
            if (!ValidText(r.HouseholdNumber, 50) || !ValidText(r.Name, 200) || !OptionalText(r.Address, 500) || !OptionalText(r.Phone, 50)
                || !OptionalText(r.City, 100) || !OptionalText(r.SubCity, 100) || !OptionalText(r.Kebele, 100))
                return Invalid("Provide a valid household number and name.");
            await LockWrites(db, ct);
            var item = await db.Households.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (r.HeadOfHouseholdPersonId is { } head && !await PersonExistsAsync(db, identityDb, head, ct)) return Invalid("The household head was not found.");
            if (await db.Households.AnyAsync(x => x.Id != id && x.HouseholdNumber == r.HouseholdNumber!.Trim(), ct))
                return Results.Conflict("Household number already exists.");
            item.HouseholdNumber = r.HouseholdNumber!.Trim();
            item.Name = r.Name.Trim();
            item.HeadOfHouseholdPersonId = r.HeadOfHouseholdPersonId;
            item.Address = r.Address?.Trim();
            item.City = r.City?.Trim();
            item.SubCity = r.SubCity?.Trim();
            item.Kebele = r.Kebele?.Trim();
            item.Phone = r.Phone?.Trim();
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Edit);

        group.MapDelete("/households/{id:guid}", async (Guid id, ParishRegistryDbContext db, ICurrentUser user, CancellationToken ct) =>
        {
            if (user.ChurchId is null) return Results.Unauthorized();
            var item = await db.Households.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();

            await LockWrites(db, ct);

            // Dependent rows use Restrict foreign keys, so unlink or remove them before deleting the household.
            db.HouseholdMembers.RemoveRange(await db.HouseholdMembers.Where(m => m.HouseholdId == id).ToListAsync(ct));
            foreach (var membership in await db.Memberships.Where(m => m.HouseholdId == id).ToListAsync(ct))
                membership.HouseholdId = null;
            foreach (var entry in await db.SacramentEntries.Where(e => e.HouseholdId == id).ToListAsync(ct))
                entry.HouseholdId = null;
            db.Households.Remove(item);

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Delete)
          .WithSummary("Delete a household and unlink the records that referenced it.");

        // Read-only view of a member's registration data. The profile is captured once at registration
        // and is never edited from this screen, so there is no write endpoint for it.
        group.MapGet("/members/{personId:guid}/profile", async (Guid personId, ParishRegistryDbContext db, CancellationToken ct) =>
        {
            var person = await db.People.FirstOrDefaultAsync(p => p.Id == personId, ct);
            if (person is null) return Results.NotFound();
            var profile = await db.MemberProfiles.FirstOrDefaultAsync(p => p.PersonId == personId, ct);
            return Results.Ok(new MemberProfileResponse(
                person.Id, person.Code, person.FullName, person.FullNameAm, person.Gender, person.Phone, person.Email,
                person.NationalId, person.DateOfBirth,
                profile?.ChristianName, profile?.MaritalStatus ?? MaritalStatus.Unknown, profile?.ConfessorPersonId,
                profile?.ConfessorName, profile?.EducationLevel, profile?.FieldOfStudy, profile?.Occupation,
                profile?.City, profile?.SubCity, profile?.Kebele, profile?.SecondaryPhone, profile?.LegacyFamilySize));
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View)
          .WithSummary("Read-only registration data for a registry member.");

        group.MapGet("/households/{id:guid}/members", async (Guid id, ParishRegistryDbContext db, CancellationToken ct) =>
            Results.Ok(await db.HouseholdMembers.Where(x => x.HouseholdId == id).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.View);
        group.MapPost("/households/{id:guid}/members", async (
            Guid id,
            HouseholdMemberRequest r,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (!Enum.IsDefined(r.Relationship)) return Invalid("Select a valid relationship.");
            await LockWrites(db, ct);
            if (!await db.Households.AnyAsync(x => x.Id == id && x.IsActive, ct) || !await PersonExistsAsync(db, identityDb, r.PersonId, ct))
                return Invalid("Household or person not found.");
            if (await db.HouseholdMembers.AnyAsync(x => x.HouseholdId == id && x.PersonId == r.PersonId, ct))
                return Results.Conflict("This person is already in the household.");
            // A person belongs to one household at a time; older links would make the roster ambiguous.
            if (await db.HouseholdMembers.AnyAsync(x => x.PersonId == r.PersonId, ct))
                return Results.Conflict("This person is already assigned to another household. Remove them from that household first.");
            var item = new HouseholdMember { HouseholdId = id, PersonId = r.PersonId, Relationship = r.Relationship };
            db.HouseholdMembers.Add(item);
            // Keep the active membership's household link consistent with the roster entry.
            var activeMembership = await db.Memberships.FirstOrDefaultAsync(x => x.PersonId == r.PersonId && x.Status == MembershipStatus.Active, ct);
            if (activeMembership is not null && activeMembership.HouseholdId is null)
            {
                activeMembership.HouseholdId = id;
            }
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord(
                "Added", "HouseholdMember", item.Id.ToString(), user.ChurchId, user.UserId, user.UserName,
                null,
                ParishRegistryAuditJson.Serialize(new { householdId = id, personId = r.PersonId, relationship = r.Relationship.ToString() })
                ), ct);
            return Results.Created($"/api/parish-registry/households/{id}/members/{item.Id}", item);
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Create);
        // DELETE /households/{id:guid}/members/{householdMemberId:guid} is mapped in ParishRegistryWorkspaceEndpoints.cs
        // (audited, clears HeadOfHouseholdPersonId, and unlinks memberships) to avoid an ambiguous route collision.

        group.MapGet("/memberships", async (ParishRegistryDbContext db, IEthiopianCalendar calendar, CancellationToken ct) =>
        {
            var items = await db.Memberships.OrderBy(x => x.MemberNumber).ToListAsync(ct);
            return Results.Ok(items.Select(x => new
            {
                x.Id,
                x.PersonId,
                x.HouseholdId,
                x.MemberNumber,
                x.Status,
                x.JoinedDate,
                joinedDateDual = ParishRegistryHelpers.ToDualDate(x.JoinedDate, calendar),
                x.EndedDate,
                endedDateDual = x.EndedDate is { } ed ? ParishRegistryHelpers.ToDualDate(ed, calendar) : null,
                x.Notes,
            }));
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);

        group.MapPost("/memberships", async (
            SaveMembershipRequest r,
            ParishRegistryDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar calendar,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var (okJoin, joinedResolved, joinErr) = ParishRegistryHelpers.ResolveOptionalDate(
                r.JoinedDate == default ? null : r.JoinedDate, r.JoinedDateInput, calendar, "JoinedDate");
            if (!okJoin || joinedResolved is null) return Invalid(joinErr ?? "Check the joined date.");
            var (okEnd, endedResolved, endErr) = ParishRegistryHelpers.ResolveOptionalDate(
                r.EndedDate, r.EndedDateInput, calendar, "EndedDate");
            if (!okEnd) return Invalid(endErr!);

            var joinedDate = joinedResolved.Value;
            if (!OptionalText(r.Notes, 2000) || !Enum.IsDefined(r.Status)
                || (r.Status == MembershipStatus.Active ? endedResolved is not null : endedResolved is null || endedResolved < joinedDate))
                return Invalid("Check the status and registration dates.");

            await LockWrites(db, ct);

            // A membership links to an existing registry person, or one is created inline from the form.
            Guid personId;
            if (r.PersonId is { } existingPerson && existingPerson != Guid.Empty)
            {
                if (!await PersonExistsAsync(db, existingPerson, ct)) return Invalid("Person not found.");
                personId = existingPerson;
            }
            else if (r.NewPerson is { } newPerson && ValidText(newPerson.FullName, 400))
            {
                // The national ID (Fayda/FIN) identifies a person, so a new registration must carry it and
                // it must not already belong to someone else. This blocks registering the same person twice.
                if (!ValidText(newPerson.NationalId, 50))
                    return Invalid("National ID / Fayda number is required for a new member.");
                var nationalId = newPerson.NationalId!.Trim();
                if (await db.People.AnyAsync(p => p.NationalId == nationalId, ct))
                    return Results.Conflict($"A member with National ID '{nationalId}' is already registered.");

                var (person, matchError) = await ParishRegistryImports.FindOrCreateParishPersonAsync(
                    db, newPerson.FullName.Trim(), newPerson.Gender, newPerson.Phone, newPerson.DateOfBirth,
                    $"P-{Guid.NewGuid():N}", ct, reuseExisting: false, nationalId: nationalId);
                if (person is null) return Invalid(matchError ?? "Unable to create the person.");
                personId = person.Id;
            }
            else
            {
                return Invalid("Select an existing person or provide a name for a new person.");
            }

            if (r.HouseholdId is { } household && !await db.Households.AnyAsync(x => x.Id == household && x.IsActive, ct))
                return Invalid("Household not found.");

            var memberNumber = string.IsNullOrWhiteSpace(r.MemberNumber) ? null : r.MemberNumber.Trim();
            if (memberNumber is null)
            {
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(
                    churchId, ParishDocumentTypes.Member, joinedDate, platformDb, sequences,
                    async number => await db.Memberships.AnyAsync(x => x.MemberNumber == number, ct), ct);
                if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                memberNumber = numRes.Number!;
            }
            else if (memberNumber.Length > 50)
            {
                return Invalid("Member number must be at most 50 characters.");
            }

            // A person may hold only one live registration.
            if (await db.Memberships.AnyAsync(x => x.MemberNumber == memberNumber, ct))
                return Results.Conflict($"Member number '{memberNumber}' already exists.");
            if (r.Status == MembershipStatus.Active &&
                await db.Memberships.AnyAsync(x => x.PersonId == personId && x.Status == MembershipStatus.Active, ct))
                return Results.Conflict("This person already has an active registration.");

            // Registration captures the parish profile in the same request, so the member is created in one step.
            if (r.Profile is { } profileInput)
            {
                if (!Enum.IsDefined(profileInput.MaritalStatus)
                    || !OptionalText(profileInput.ChristianName, 200)
                    || !OptionalText(profileInput.ConfessorName, 200)
                    || !OptionalText(profileInput.EducationLevel, 100)
                    || !OptionalText(profileInput.FieldOfStudy, 200)
                    || !OptionalText(profileInput.Occupation, 200)
                    || !OptionalText(profileInput.City, 100)
                    || !OptionalText(profileInput.SubCity, 100)
                    || !OptionalText(profileInput.Kebele, 100)
                    || !OptionalText(profileInput.SecondaryPhone, 50)
                    || profileInput.LegacyFamilySize is < 0)
                    return Invalid("Check the parish member profile fields.");
                if (profileInput.ConfessorPersonId is { } confessor && !await PersonExistsAsync(db, confessor, ct))
                    return Invalid("Confessor person not found.");

                var memberProfile = await db.MemberProfiles.FirstOrDefaultAsync(p => p.PersonId == personId, ct);
                if (memberProfile is null)
                {
                    memberProfile = new ParishMemberProfile { PersonId = personId };
                    db.MemberProfiles.Add(memberProfile);
                }

                memberProfile.ChristianName = profileInput.ChristianName?.Trim();
                memberProfile.MaritalStatus = profileInput.MaritalStatus;
                memberProfile.ConfessorPersonId = profileInput.ConfessorPersonId;
                memberProfile.ConfessorName = profileInput.ConfessorName?.Trim();
                memberProfile.EducationLevel = profileInput.EducationLevel?.Trim();
                memberProfile.FieldOfStudy = profileInput.FieldOfStudy?.Trim();
                memberProfile.Occupation = profileInput.Occupation?.Trim();
                memberProfile.City = profileInput.City?.Trim();
                memberProfile.SubCity = profileInput.SubCity?.Trim();
                memberProfile.Kebele = profileInput.Kebele?.Trim();
                memberProfile.SecondaryPhone = profileInput.SecondaryPhone?.Trim();
                memberProfile.LegacyFamilySize = profileInput.LegacyFamilySize;
            }

            var item = new ParishMembership
            {
                PersonId = personId,
                HouseholdId = r.HouseholdId,
                MemberNumber = memberNumber,
                Status = r.Status,
                JoinedDate = joinedDate,
                EndedDate = endedResolved,
                Notes = r.Notes?.Trim(),
            };
            db.Memberships.Add(item);
            db.MembershipStatusEntries.Add(new MembershipStatusEntry
            {
                MembershipId = item.Id,
                Status = item.Status,
                EffectiveDate = item.Status == MembershipStatus.Active ? item.JoinedDate : item.EndedDate!.Value,
                Reason = "Initial registration",
            });
            await SyncHouseholdMembershipAsync(db, personId, r.HouseholdId, r.HouseholdRelationship, ct);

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
            await SyncHouseholdMembershipAsync(db, item.PersonId, r.HouseholdId, null, ct);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Edit);

        group.MapPut("/memberships/{id:guid}/status", async (Guid id, ChangeStatusRequest r, ParishRegistryDbContext db, IEthiopianCalendar calendar, IAuditLog audit, ICurrentUser user, CancellationToken ct) =>
        {
            var (okDate, effectiveResolved, dateErr) = ParishRegistryHelpers.ResolveOptionalDate(
                r.EffectiveDate == default ? null : r.EffectiveDate, r.EffectiveDateInput, calendar, "EffectiveDate");
            if (!Enum.IsDefined(r.Status) || !okDate || effectiveResolved is null)
                return Invalid(dateErr ?? "Valid status and effective date required.");
            if (!OptionalText(r.Reason, 500)) return Invalid("The status reason must be at most 500 characters.");
            var effectiveDate = effectiveResolved.Value;

            await LockWrites(db, ct);
            var item = await db.Memberships.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status == r.Status) return Results.Conflict("The membership already has this status.");
            var lastDate = await db.MembershipStatusEntries.Where(x => x.MembershipId == id)
                .Select(x => (DateOnly?)x.EffectiveDate).MaxAsync(ct) ?? item.JoinedDate;
            if (effectiveDate < lastDate || effectiveDate < item.JoinedDate) return Invalid("Status date precedes the current history.");
            if (r.Status == MembershipStatus.Active && await db.Memberships.AnyAsync(x => x.Id != id && x.PersonId == item.PersonId && x.Status == MembershipStatus.Active, ct))
                return Results.Conflict("Another active registration exists.");
            var previousStatus = item.Status;
            item.Status = r.Status; item.EndedDate = r.Status == MembershipStatus.Active ? null : effectiveDate;
            db.MembershipStatusEntries.Add(new MembershipStatusEntry
            {
                MembershipId = id,
                Status = r.Status,
                EffectiveDate = effectiveDate,
                Reason = string.IsNullOrWhiteSpace(r.Reason) ? null : r.Reason.Trim(),
            });
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord(
                "StatusChanged", "ParishMembership", item.Id.ToString(), user.ChurchId, user.UserId, user.UserName,
                ParishRegistryAuditJson.Serialize(new { status = previousStatus.ToString() }),
                ParishRegistryAuditJson.Serialize(new { status = r.Status.ToString(), effectiveDate = effectiveDate.ToString("yyyy-MM-dd"), reason = string.IsNullOrWhiteSpace(r.Reason) ? null : r.Reason.Trim() })
                ), ct);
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

        group.MapGet("/sacraments", async (ParishRegistryDbContext db, IdentityDbContext identityDb, IEthiopianCalendar calendar, CancellationToken ct) =>
        {
            var entries = await db.SacramentEntries.OrderByDescending(x => x.EventDate).ToListAsync(ct);
            var ids = entries.Select(e => e.Id).ToList();
            var baptisms = await db.BaptismDetails.Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);
            var converts = await db.ConvertBaptismDetails.Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);
            var marriages = await db.MarriageDetails.Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);
            var deaths = await db.DeathBurialDetails.Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);

            // Resolve person names inside the registry module so the page does not need Identity's people permission.
            var personIds = entries
                .SelectMany(e => e.RelatedPersonId is { } related ? new[] { e.PersonId, related } : new[] { e.PersonId })
                .Distinct()
                .ToList();
            var people = personIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await identityDb.People
                    .Where(p => personIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.FullName })
                    .ToDictionaryAsync(p => p.Id, p => p.FullName, ct);

            return Results.Ok(entries.Select(e => new SacramentEntryResponse(
                e.Id, e.EntryNumber, e.Type, e.PersonId, e.RelatedPersonId, e.HouseholdId,
                e.EventDate, ParishRegistryHelpers.ToDualDate(e.EventDate, calendar),
                e.Location, e.Officiant, e.ChristianName, e.ConfessorPersonId, e.ConfessorName,
                e.ContactPhone, e.LegacySerialNumber, e.CorrectsEntryId, e.CorrectionReason, e.Notes,
                e.CreatedAtUtc,
                baptisms.GetValueOrDefault(e.Id),
                converts.GetValueOrDefault(e.Id),
                marriages.GetValueOrDefault(e.Id),
                deaths.GetValueOrDefault(e.Id),
                people.GetValueOrDefault(e.PersonId),
                e.RelatedPersonId is { } relatedId ? people.GetValueOrDefault(relatedId) : null)));
        }).RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.View);

        group.MapPost("/sacraments", async (
            AddSacramentEntryRequest r,
            ParishRegistryDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar calendar,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var (okDate, eventDateResolved, dateErr) = ParishRegistryHelpers.ResolveOptionalDate(
                r.EventDate == default ? null : r.EventDate, r.EventDateInput, calendar, "EventDate");
            if (!okDate || eventDateResolved is null)
                return Invalid(dateErr ?? "Event date is required.");
            var eventDate = eventDateResolved.Value;

            if (!Enum.IsDefined(r.Type) || !OptionalText(r.Location, 300)
                || !OptionalText(r.Officiant, 200) || !OptionalText(r.ChristianName, 200)
                || !OptionalText(r.ConfessorName, 200) || !OptionalText(r.ContactPhone, 50)
                || !OptionalText(r.LegacySerialNumber, 50) || !OptionalText(r.CorrectionReason, 2000)
                || !OptionalText(r.Notes, 4000))
                return Invalid("Invalid register entry.");

            await LockWrites(db, ct);

            // The entry links to an existing person, or one is created inline (for example, an infant).
            Guid personId;
            if (r.PersonId is { } existingPerson && existingPerson != Guid.Empty)
            {
                if (!await PersonExistsAsync(db, existingPerson, ct)) return Invalid("Person not found.");
                personId = existingPerson;
            }
            else if (r.NewPerson is { } newPerson && ValidText(newPerson.FullName, 400))
            {
                var (person, matchError) = await ParishRegistryImports.FindOrCreateParishPersonAsync(
                    db, newPerson.FullName.Trim(), newPerson.Gender, newPerson.Phone, newPerson.DateOfBirth,
                    $"P-{Guid.NewGuid():N}", ct, reuseExisting: false);
                if (person is null) return Invalid(matchError ?? "Unable to create the person.");
                personId = person.Id;
            }
            else
            {
                return Invalid("Select an existing person or provide a name for a new person.");
            }

            if ((r.RelatedPersonId is { } related && !await PersonExistsAsync(db, related, ct))
                || (r.ConfessorPersonId is { } confessor && !await PersonExistsAsync(db, confessor, ct)))
                return Invalid("Person not found.");
            if (r.HouseholdId is { } household && !await db.Households.AnyAsync(x => x.Id == household, ct))
                return Invalid("Household not found.");
            if (r.CorrectsEntryId is { } original && (string.IsNullOrWhiteSpace(r.CorrectionReason) || !await db.SacramentEntries.AnyAsync(x => x.Id == original, ct)))
                return Invalid("A correction requires an existing entry and a reason.");

            var entryNumber = string.IsNullOrWhiteSpace(r.EntryNumber) ? null : r.EntryNumber.Trim();
            if (entryNumber is null)
            {
                var docType = ParishDocumentTypes.ForSacrament(r.Type);
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(churchId, docType, eventDate, platformDb, sequences,
                    async number => await db.SacramentEntries.AnyAsync(x => x.EntryNumber == number, ct), ct);
                if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                entryNumber = numRes.Number!;
            }
            else if (entryNumber.Length > 50)
            {
                return Invalid("Entry number must be at most 50 characters.");
            }
            else if (await db.SacramentEntries.AnyAsync(x => x.EntryNumber == entryNumber, ct))
            {
                return Results.Conflict("Entry number already exists.");
            }

            var item = new SacramentRegisterEntry
            {
                EntryNumber = entryNumber,
                Type = r.Type,
                PersonId = personId,
                RelatedPersonId = r.RelatedPersonId,
                HouseholdId = r.HouseholdId,
                EventDate = eventDate,
                Location = r.Location?.Trim(),
                Officiant = r.Officiant?.Trim(),
                ChristianName = r.ChristianName?.Trim(),
                ConfessorPersonId = r.ConfessorPersonId,
                ConfessorName = r.ConfessorName?.Trim(),
                ContactPhone = r.ContactPhone?.Trim(),
                LegacySerialNumber = r.LegacySerialNumber?.Trim(),
                CorrectsEntryId = r.CorrectsEntryId,
                CorrectionReason = r.CorrectionReason?.Trim(),
                Notes = r.Notes?.Trim(),
            };
            db.SacramentEntries.Add(item);

            BaptismRegisterDetail? bapDetail = null;
            ConvertBaptismRegisterDetail? convDetail = null;
            MarriageRegisterDetail? marDetail = null;
            DeathBurialRegisterDetail? deathDetail = null;

            if (r.Type == SacramentType.Baptism && r.BaptismDetail is { } bd)
            {
                var (okBirth, birthDate, birthErr) = ParishRegistryHelpers.ResolveOptionalDate(bd.BirthDate, bd.BirthDateInput, calendar, "BirthDate");
                if (!okBirth) return Invalid(birthErr!);
                if (birthDate is { } b && eventDate < b) return Invalid("Baptism date cannot precede birth date.");
                if (bd.MotherPersonId is { } mother && !await PersonExistsAsync(db, mother, ct)) return Invalid("Mother person not found.");
                if (!OptionalText(bd.MotherName, 200) || !OptionalText(bd.BirthCertificateNumber, 100)) return Invalid("Invalid baptism detail.");
                bapDetail = new BaptismRegisterDetail
                {
                    SacramentEntryId = item.Id,
                    BirthDate = birthDate,
                    MotherPersonId = bd.MotherPersonId,
                    MotherName = bd.MotherName?.Trim(),
                    BirthCertificateNumber = bd.BirthCertificateNumber?.Trim(),
                };
                db.BaptismDetails.Add(bapDetail);
            }
            else if (r.Type == SacramentType.AdultConvertBaptism && r.ConvertBaptismDetail is { } cd)
            {
                if (cd.AgeAtBaptism is < 0 or > 150 || !OptionalText(cd.PreviousDenomination, 200)
                    || !OptionalText(cd.City, 100) || !OptionalText(cd.SubCity, 100) || !OptionalText(cd.Kebele, 100))
                    return Invalid("Invalid convert baptism detail.");
                convDetail = new ConvertBaptismRegisterDetail
                {
                    SacramentEntryId = item.Id,
                    AgeAtBaptism = cd.AgeAtBaptism,
                    PreviousDenomination = cd.PreviousDenomination?.Trim(),
                    City = cd.City?.Trim(),
                    SubCity = cd.SubCity?.Trim(),
                    Kebele = cd.Kebele?.Trim(),
                };
                db.ConvertBaptismDetails.Add(convDetail);
            }
            else if (r.Type == SacramentType.Marriage && r.MarriageDetail is { } md)
            {
                if (!OptionalText(md.GroomChristianName, 200) || !OptionalText(md.BrideChristianName, 200) || !OptionalText(md.MarriageCertificateNumber, 100))
                    return Invalid("Invalid marriage detail.");
                marDetail = new MarriageRegisterDetail
                {
                    SacramentEntryId = item.Id,
                    GroomChristianName = md.GroomChristianName?.Trim(),
                    BrideChristianName = md.BrideChristianName?.Trim(),
                    MarriageCertificateNumber = md.MarriageCertificateNumber?.Trim(),
                };
                db.MarriageDetails.Add(marDetail);
            }
            else if (r.Type == SacramentType.Funeral && r.DeathBurialDetail is { } dd)
            {
                var (okDeath, deathDate, deathErr) = ParishRegistryHelpers.ResolveOptionalDate(dd.DeathDate, dd.DeathDateInput, calendar, "DeathDate");
                var (okBurial, burialDate, burialErr) = ParishRegistryHelpers.ResolveOptionalDate(dd.BurialDate, dd.BurialDateInput, calendar, "BurialDate");
                if (!okDeath) return Invalid(deathErr!);
                if (!okBurial) return Invalid(burialErr!);
                if (deathDate is { } d && burialDate is { } bu && bu < d) return Invalid("Burial date cannot precede death date.");
                if (dd.AgeAtDeath is < 0 or > 150 || !OptionalText(dd.CauseOfDeath, 500)
                    || !OptionalText(dd.NextOfKinName, 200) || !OptionalText(dd.NextOfKinRelationship, 100)
                    || !OptionalText(dd.NextOfKinPhone, 50))
                    return Invalid("Invalid death/burial detail.");
                deathDetail = new DeathBurialRegisterDetail
                {
                    SacramentEntryId = item.Id,
                    AgeAtDeath = dd.AgeAtDeath,
                    DeathDate = deathDate,
                    BurialDate = burialDate,
                    CauseOfDeath = dd.CauseOfDeath?.Trim(),
                    NextOfKinName = dd.NextOfKinName?.Trim(),
                    NextOfKinRelationship = dd.NextOfKinRelationship?.Trim(),
                    NextOfKinPhone = dd.NextOfKinPhone?.Trim(),
                };
                db.DeathBurialDetails.Add(deathDetail);
            }

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/parish-registry/sacraments/{item.Id}", new SacramentEntryResponse(
                item.Id, item.EntryNumber, item.Type, item.PersonId, item.RelatedPersonId, item.HouseholdId,
                item.EventDate, ParishRegistryHelpers.ToDualDate(item.EventDate, calendar),
                item.Location, item.Officiant, item.ChristianName, item.ConfessorPersonId, item.ConfessorName,
                item.ContactPhone, item.LegacySerialNumber, item.CorrectsEntryId, item.CorrectionReason, item.Notes,
                item.CreatedAtUtc, bapDetail, convDetail, marDetail, deathDetail));
        }).RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Create);

        group.MapPut("/sacraments/{id:guid}", async (
            Guid id,
            AddSacramentEntryRequest r,
            ParishRegistryDbContext db,
            IEthiopianCalendar calendar,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.SacramentEntries.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();

            var (okDate, eventDateResolved, dateErr) = ParishRegistryHelpers.ResolveOptionalDate(
                r.EventDate == default ? null : r.EventDate, r.EventDateInput, calendar, "EventDate");
            if (!okDate || eventDateResolved is null)
                return Invalid(dateErr ?? "Event date is required.");
            var eventDate = eventDateResolved.Value;

            if (!Enum.IsDefined(r.Type) || !OptionalText(r.Location, 300)
                || !OptionalText(r.Officiant, 200) || !OptionalText(r.ChristianName, 200)
                || !OptionalText(r.ConfessorName, 200) || !OptionalText(r.ContactPhone, 50)
                || !OptionalText(r.LegacySerialNumber, 50) || !OptionalText(r.CorrectionReason, 2000)
                || !OptionalText(r.Notes, 4000))
                return Invalid("Invalid register entry.");

            await LockWrites(db, ct);

            // The entry keeps its person unless another existing person (or a new one) is supplied.
            Guid personId;
            if (r.PersonId is { } existingPerson && existingPerson != Guid.Empty)
            {
                if (!await PersonExistsAsync(db, existingPerson, ct)) return Invalid("Person not found.");
                personId = existingPerson;
            }
            else if (r.NewPerson is { } newPerson && ValidText(newPerson.FullName, 400))
            {
                var (person, matchError) = await ParishRegistryImports.FindOrCreateParishPersonAsync(
                    db, newPerson.FullName.Trim(), newPerson.Gender, newPerson.Phone, newPerson.DateOfBirth,
                    $"P-{Guid.NewGuid():N}", ct, reuseExisting: false);
                if (person is null) return Invalid(matchError ?? "Unable to create the person.");
                personId = person.Id;
            }
            else
            {
                personId = item.PersonId;
            }

            if ((r.RelatedPersonId is { } related && !await PersonExistsAsync(db, related, ct))
                || (r.ConfessorPersonId is { } confessor && !await PersonExistsAsync(db, confessor, ct)))
                return Invalid("Person not found.");
            if (r.HouseholdId is { } household && !await db.Households.AnyAsync(x => x.Id == household, ct))
                return Invalid("Household not found.");

            // The existing number is kept unless an explicit, different one is supplied.
            var entryNumber = string.IsNullOrWhiteSpace(r.EntryNumber) ? item.EntryNumber : r.EntryNumber.Trim();
            if (entryNumber.Length > 50) return Invalid("Entry number must be at most 50 characters.");
            if (!string.Equals(entryNumber, item.EntryNumber, StringComparison.Ordinal)
                && await db.SacramentEntries.AnyAsync(x => x.EntryNumber == entryNumber && x.Id != id, ct))
                return Results.Conflict("Entry number already exists.");

            item.EntryNumber = entryNumber;
            item.Type = r.Type;
            item.PersonId = personId;
            item.RelatedPersonId = r.RelatedPersonId;
            item.HouseholdId = r.HouseholdId;
            item.EventDate = eventDate;
            item.Location = r.Location?.Trim();
            item.Officiant = r.Officiant?.Trim();
            item.ChristianName = r.ChristianName?.Trim();
            item.ConfessorPersonId = r.ConfessorPersonId;
            item.ConfessorName = r.ConfessorName?.Trim();
            item.ContactPhone = r.ContactPhone?.Trim();
            item.LegacySerialNumber = r.LegacySerialNumber?.Trim();
            item.Notes = r.Notes?.Trim();

            // The type-specific detail row is updated in place (the one-to-one (ChurchId, SacramentEntryId)
            // unique index forbids deleting and re-inserting it in the same save); rows of other types are
            // removed so a changed register type cannot leave stale detail.
            var existingBap = await db.BaptismDetails.FirstOrDefaultAsync(d => d.SacramentEntryId == id, ct);
            var existingConv = await db.ConvertBaptismDetails.FirstOrDefaultAsync(d => d.SacramentEntryId == id, ct);
            var existingMar = await db.MarriageDetails.FirstOrDefaultAsync(d => d.SacramentEntryId == id, ct);
            var existingDeath = await db.DeathBurialDetails.FirstOrDefaultAsync(d => d.SacramentEntryId == id, ct);

            BaptismRegisterDetail? bapDetail = null;
            ConvertBaptismRegisterDetail? convDetail = null;
            MarriageRegisterDetail? marDetail = null;
            DeathBurialRegisterDetail? deathDetail = null;

            if (r.Type == SacramentType.Baptism && r.BaptismDetail is { } bd)
            {
                var (okBirth, birthDate, birthErr) = ParishRegistryHelpers.ResolveOptionalDate(bd.BirthDate, bd.BirthDateInput, calendar, "BirthDate");
                if (!okBirth) return Invalid(birthErr!);
                if (birthDate is { } b && eventDate < b) return Invalid("Baptism date cannot precede birth date.");
                if (bd.MotherPersonId is { } mother && !await PersonExistsAsync(db, mother, ct)) return Invalid("Mother person not found.");
                if (!OptionalText(bd.MotherName, 200) || !OptionalText(bd.BirthCertificateNumber, 100)) return Invalid("Invalid baptism detail.");
                bapDetail = existingBap ?? new BaptismRegisterDetail { SacramentEntryId = item.Id };
                bapDetail.BirthDate = birthDate;
                bapDetail.MotherPersonId = bd.MotherPersonId;
                bapDetail.MotherName = bd.MotherName?.Trim();
                bapDetail.BirthCertificateNumber = bd.BirthCertificateNumber?.Trim();
                if (existingBap is null) db.BaptismDetails.Add(bapDetail);
                if (existingConv is not null) db.ConvertBaptismDetails.Remove(existingConv);
                if (existingMar is not null) db.MarriageDetails.Remove(existingMar);
                if (existingDeath is not null) db.DeathBurialDetails.Remove(existingDeath);
            }
            else if (r.Type == SacramentType.AdultConvertBaptism && r.ConvertBaptismDetail is { } cd)
            {
                if (cd.AgeAtBaptism is < 0 or > 150 || !OptionalText(cd.PreviousDenomination, 200)
                    || !OptionalText(cd.City, 100) || !OptionalText(cd.SubCity, 100) || !OptionalText(cd.Kebele, 100))
                    return Invalid("Invalid convert baptism detail.");
                convDetail = existingConv ?? new ConvertBaptismRegisterDetail { SacramentEntryId = item.Id };
                convDetail.AgeAtBaptism = cd.AgeAtBaptism;
                convDetail.PreviousDenomination = cd.PreviousDenomination?.Trim();
                convDetail.City = cd.City?.Trim();
                convDetail.SubCity = cd.SubCity?.Trim();
                convDetail.Kebele = cd.Kebele?.Trim();
                if (existingConv is null) db.ConvertBaptismDetails.Add(convDetail);
                if (existingBap is not null) db.BaptismDetails.Remove(existingBap);
                if (existingMar is not null) db.MarriageDetails.Remove(existingMar);
                if (existingDeath is not null) db.DeathBurialDetails.Remove(existingDeath);
            }
            else if (r.Type == SacramentType.Marriage && r.MarriageDetail is { } md)
            {
                if (!OptionalText(md.GroomChristianName, 200) || !OptionalText(md.BrideChristianName, 200) || !OptionalText(md.MarriageCertificateNumber, 100))
                    return Invalid("Invalid marriage detail.");
                marDetail = existingMar ?? new MarriageRegisterDetail { SacramentEntryId = item.Id };
                marDetail.GroomChristianName = md.GroomChristianName?.Trim();
                marDetail.BrideChristianName = md.BrideChristianName?.Trim();
                marDetail.MarriageCertificateNumber = md.MarriageCertificateNumber?.Trim();
                if (existingMar is null) db.MarriageDetails.Add(marDetail);
                if (existingBap is not null) db.BaptismDetails.Remove(existingBap);
                if (existingConv is not null) db.ConvertBaptismDetails.Remove(existingConv);
                if (existingDeath is not null) db.DeathBurialDetails.Remove(existingDeath);
            }
            else if (r.Type == SacramentType.Funeral && r.DeathBurialDetail is { } dd)
            {
                var (okDeath, deathDate, deathErr) = ParishRegistryHelpers.ResolveOptionalDate(dd.DeathDate, dd.DeathDateInput, calendar, "DeathDate");
                var (okBurial, burialDate, burialErr) = ParishRegistryHelpers.ResolveOptionalDate(dd.BurialDate, dd.BurialDateInput, calendar, "BurialDate");
                if (!okDeath) return Invalid(deathErr!);
                if (!okBurial) return Invalid(burialErr!);
                if (deathDate is { } d && burialDate is { } bu && bu < d) return Invalid("Burial date cannot precede death date.");
                if (dd.AgeAtDeath is < 0 or > 150 || !OptionalText(dd.CauseOfDeath, 500)
                    || !OptionalText(dd.NextOfKinName, 200) || !OptionalText(dd.NextOfKinRelationship, 100)
                    || !OptionalText(dd.NextOfKinPhone, 50))
                    return Invalid("Invalid death/burial detail.");
                deathDetail = existingDeath ?? new DeathBurialRegisterDetail { SacramentEntryId = item.Id };
                deathDetail.AgeAtDeath = dd.AgeAtDeath;
                deathDetail.DeathDate = deathDate;
                deathDetail.BurialDate = burialDate;
                deathDetail.CauseOfDeath = dd.CauseOfDeath?.Trim();
                deathDetail.NextOfKinName = dd.NextOfKinName?.Trim();
                deathDetail.NextOfKinRelationship = dd.NextOfKinRelationship?.Trim();
                deathDetail.NextOfKinPhone = dd.NextOfKinPhone?.Trim();
                if (existingDeath is null) db.DeathBurialDetails.Add(deathDetail);
                if (existingBap is not null) db.BaptismDetails.Remove(existingBap);
                if (existingConv is not null) db.ConvertBaptismDetails.Remove(existingConv);
                if (existingMar is not null) db.MarriageDetails.Remove(existingMar);
            }
            else
            {
                // No type-specific detail (for example a catechumen entry): clear any stale rows.
                if (existingBap is not null) db.BaptismDetails.Remove(existingBap);
                if (existingConv is not null) db.ConvertBaptismDetails.Remove(existingConv);
                if (existingMar is not null) db.MarriageDetails.Remove(existingMar);
                if (existingDeath is not null) db.DeathBurialDetails.Remove(existingDeath);
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new SacramentEntryResponse(
                item.Id, item.EntryNumber, item.Type, item.PersonId, item.RelatedPersonId, item.HouseholdId,
                item.EventDate, ParishRegistryHelpers.ToDualDate(item.EventDate, calendar),
                item.Location, item.Officiant, item.ChristianName, item.ConfessorPersonId, item.ConfessorName,
                item.ContactPhone, item.LegacySerialNumber, item.CorrectsEntryId, item.CorrectionReason, item.Notes,
                item.CreatedAtUtc, bapDetail, convDetail, marDetail, deathDetail));
        }).RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Edit);

        group.MapDelete("/sacraments/{id:guid}", async (
            Guid id,
            ParishRegistryDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is null) return Results.Unauthorized();
            var item = await db.SacramentEntries.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();

            await LockWrites(db, ct);

            // Detail rows use a Restrict foreign key, so they must be removed before the entry.
            db.BaptismDetails.RemoveRange(await db.BaptismDetails.Where(d => d.SacramentEntryId == id).ToListAsync(ct));
            db.ConvertBaptismDetails.RemoveRange(await db.ConvertBaptismDetails.Where(d => d.SacramentEntryId == id).ToListAsync(ct));
            db.MarriageDetails.RemoveRange(await db.MarriageDetails.Where(d => d.SacramentEntryId == id).ToListAsync(ct));
            db.DeathBurialDetails.RemoveRange(await db.DeathBurialDetails.Where(d => d.SacramentEntryId == id).ToListAsync(ct));

            // A person created inline with a register entry exists only for that entry. When their last record is
            // gone they are no longer a parish member, so they are removed from every family roster and from the
            // person picker too. Someone still referenced elsewhere is kept.
            var personId = item.PersonId;
            db.SacramentEntries.Remove(item);

            var stillRecorded = await db.Memberships.AnyAsync(x => x.PersonId == personId, ct)
                || await db.SacramentEntries.AnyAsync(x => x.Id != id && (x.PersonId == personId || x.RelatedPersonId == personId || x.ConfessorPersonId == personId), ct)
                || await db.BaptismDetails.AnyAsync(d => d.SacramentEntryId != id && d.MotherPersonId == personId, ct);
            if (!stillRecorded)
            {
                db.HouseholdMembers.RemoveRange(await db.HouseholdMembers.Where(x => x.PersonId == personId).ToListAsync(ct));
                foreach (var household in await db.Households.Where(x => x.HeadOfHouseholdPersonId == personId).ToListAsync(ct))
                    household.HeadOfHouseholdPersonId = null;
                db.MemberProfiles.RemoveRange(await db.MemberProfiles.Where(x => x.PersonId == personId).ToListAsync(ct));
                db.People.RemoveRange(await db.People.Where(x => x.Id == personId).ToListAsync(ct));
            }

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Delete);

        group.MapParishRegistryImportEndpoints();

        return app;
    }
}
