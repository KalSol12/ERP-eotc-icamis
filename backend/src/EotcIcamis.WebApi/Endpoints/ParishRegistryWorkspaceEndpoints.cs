using System.Globalization;
using System.Text.Json;
using System.Net.Mail;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Organization.Domain;
using EotcIcamis.ParishRegistry.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Parish Registry workspace endpoints: dashboard, member directory, member registration and profile
/// overview, confessor management, household roster management, sacrament correction history and
/// reports. Every endpoint reuses the existing registry entities and page permissions.
/// </summary>
public static class ParishRegistryWorkspaceEndpoints
{
    private static IResult Invalid(string message) => Results.Problem(detail: message, statusCode: 400);
    private static bool ValidText(string? text, int max) => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= max;
    private static bool OptionalText(string? text, int max) => text is null || text.Length <= max;
    private static bool ValidEmail(string? email) => string.IsNullOrWhiteSpace(email) || MailAddress.TryCreate(email.Trim(), out _);

    private static Task LockWrites(ParishRegistryDbContext db, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(7146283501)", ct);

    private static string? NormalizePersonGender(string? raw)
    {
        var normalized = ParishRegistryInsights.NormalizeGender(raw);
        return normalized == "Unknown" ? null : normalized;
    }

    public static IEndpointRouteBuilder MapParishRegistryWorkspaceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/parish-registry").WithTags("Parish Registry").RequireAuthorization();

        MapDashboard(group);
        MapMembers(group);
        MapConfessors(group);
        MapHouseholds(group);
        MapSacraments(group);
        MapReports(group);

        return app;
    }

    // ---------------------------------------------------------------- Dashboard

    private static void MapDashboard(RouteGroupBuilder group)
    {
        group.MapGet("/dashboard", async (
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            IClock clock,
            CancellationToken ct) =>
        {
            var now = clock.UtcNow;
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            var memberships = await db.Memberships.AsNoTracking().ToListAsync(ct);
            var personIds = memberships.Select(m => m.PersonId).Distinct().ToList();
            var people = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, personIds, ct);
            var households = await db.Households.AsNoTracking().ToListAsync(ct);
            var profiles = await db.MemberProfiles.AsNoTracking().ToListAsync(ct);
            var sacraments = await db.SacramentEntries.AsNoTracking()
                .Select(e => new { e.Id, e.Type, e.PersonId })
                .ToListAsync(ct);
            var statusEntries = await db.MembershipStatusEntries.AsNoTracking().ToListAsync(ct);

            int CountByStatus(MembershipStatus status) => memberships.Count(m => m.Status == status);

            var activeMemberships = memberships.Where(m => m.Status == MembershipStatus.Active).ToList();
            var activePersonIds = activeMemberships.Select(m => m.PersonId).ToHashSet();

            // Demographics are counted per person, so a re-registered member is never counted twice.
            var distinctPeople = personIds
                .Select(id => people.GetValueOrDefault(id))
                .Where(p => p is not null)
                .Select(p => p!)
                .ToList();
            var male = distinctPeople.Count(p => ParishRegistryInsights.NormalizeGender(p.Gender) == "Male");
            var female = distinctPeople.Count(p => ParishRegistryInsights.NormalizeGender(p.Gender) == "Female");

            var ageGroups = Enum.GetValues<ParishAgeGroup>()
                .Select(group => new CountItem(
                    ParishRegistryInsights.Label(group),
                    distinctPeople.Count(p => ParishRegistryInsights.GetAgeGroup(p.DateOfBirth, today) == group)))
                .ToList();

            var statusDistribution = Enum.GetValues<MembershipStatus>()
                .Select(status => new CountItem(status.ToString(), CountByStatus(status)))
                .ToList();

            var sacramentsByType = Enum.GetValues<SacramentType>()
                .Select(type => new CountItem(ParishWorkspaceSupport.SacramentLabel(type), sacraments.Count(s => s.Type == type)))
                .ToList();

            var thirtyDaysAgo = now.AddDays(-30);
            var recentRegistrations = memberships
                .OrderByDescending(m => m.CreatedAtUtc)
                .Take(8)
                .Select(m =>
                {
                    var person = people.GetValueOrDefault(m.PersonId);
                    return new RecentRegistrationDto(
                        m.Id, m.PersonId, m.MemberNumber,
                        person?.FullName ?? "Unknown person", person?.FullNameAm,
                        m.Status, m.JoinedDate, m.CreatedAtUtc);
                })
                .ToList();

            var membershipById = memberships.ToDictionary(m => m.Id);
            var recentStatusChanges = statusEntries
                .OrderByDescending(e => e.EffectiveDate)
                .ThenByDescending(e => e.CreatedAtUtc)
                .Take(8)
                .Select(e =>
                {
                    if (!membershipById.TryGetValue(e.MembershipId, out var membership))
                    {
                        return null;
                    }

                    var person = people.GetValueOrDefault(membership.PersonId);
                    return new RecentStatusChangeDto(
                        membership.Id, membership.PersonId, membership.MemberNumber,
                        person?.FullName ?? "Unknown person", e.Status, e.EffectiveDate, e.Reason, e.CreatedAtUtc);
                })
                .Where(item => item is not null)
                .Select(item => item!)
                .ToList();

            var profileByPerson = profiles.ToDictionary(p => p.PersonId);
            var membersWithoutHousehold = activeMemberships.Count(m => m.HouseholdId is null);
            var membersWithoutConfessor = activeMemberships.Count(m =>
                !profileByPerson.TryGetValue(m.PersonId, out var profile)
                || (profile.ConfessorPersonId is null && string.IsNullOrWhiteSpace(profile.ConfessorName)));
            var householdsWithoutHead = households.Count(h => h.IsActive && h.HeadOfHouseholdPersonId is null);
            var householdMemberIds = (await db.HouseholdMembers.AsNoTracking()
                .Select(m => m.HouseholdId)
                .Distinct()
                .ToListAsync(ct)).ToHashSet();
            var householdsWithoutMembers = households.Count(h => h.IsActive && !householdMemberIds.Contains(h.Id));
            var baptisedPeople = sacraments
                .Where(s => s.Type == SacramentType.Baptism || s.Type == SacramentType.AdultConvertBaptism)
                .Select(s => s.PersonId)
                .ToHashSet();
            var membersWithoutBaptism = activeMemberships.Count(m => !baptisedPeople.Contains(m.PersonId));

            var pendingTasks = new List<PendingTaskDto>
            {
                new("members-without-household", "Active members not linked to a household",
                    "Assign each active member to a household so family records stay complete.",
                    membersWithoutHousehold, "members"),
                new("members-without-confessor", "Active members without a confessor",
                    "Record the ንስሐ አባት (confessor) for every active member.",
                    membersWithoutConfessor, "confessors"),
                new("households-without-head", "Households without a head",
                    "Choose a head for each active household.",
                    householdsWithoutHead, "households"),
                new("households-without-members", "Active households with no linked members",
                    "Link the household roster or mark the household inactive.",
                    householdsWithoutMembers, "households"),
                new("members-without-baptism", "Active members without a baptism record",
                    "Add the baptism entry in the sacrament registry where one exists.",
                    membersWithoutBaptism, "sacraments"),
            };

            return Results.Ok(new ParishDashboardResponse(
                TotalMembers: memberships.Count,
                ActiveMembers: CountByStatus(MembershipStatus.Active),
                InactiveMembers: CountByStatus(MembershipStatus.Inactive),
                TransferredMembers: CountByStatus(MembershipStatus.Transferred),
                DeceasedMembers: CountByStatus(MembershipStatus.Deceased),
                NewRegistrationsLast30Days: memberships.Count(m => m.CreatedAtUtc >= thirtyDaysAgo),
                MaleMembers: male,
                FemaleMembers: female,
                UnknownGenderMembers: distinctPeople.Count - male - female,
                AgeGroups: ageGroups,
                TotalHouseholds: households.Count,
                ActiveHouseholds: households.Count(h => h.IsActive),
                MembersWithoutHousehold: membersWithoutHousehold,
                SacramentEntries: sacraments.Count,
                SacramentsByType: sacramentsByType,
                StatusDistribution: statusDistribution,
                RecentRegistrations: recentRegistrations,
                RecentStatusChanges: recentStatusChanges,
                PendingTasks: pendingTasks));
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);
    }

    // ---------------------------------------------------------------- Members

    private static void MapMembers(RouteGroupBuilder group)
    {
        group.MapGet("/members", async (
            string? search, string? status, string? gender, string? ageGroup, Guid? unitId, string? household,
            string? sort, string? direction, int? page, int? pageSize,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            IEthiopianCalendar calendar,
            IClock clock,
            CancellationToken ct) =>
        {
            var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
            var memberships = await db.Memberships.AsNoTracking().ToListAsync(ct);
            var people = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, memberships.Select(m => m.PersonId), ct);
            var households = (await db.Households.AsNoTracking().ToListAsync(ct)).ToDictionary(h => h.Id);
            var openTerms = await db.MembershipUnitTerms.AsNoTracking().Where(t => t.EndDate == null).ToListAsync(ct);

            IEnumerable<ParishMembership> query = memberships;
            if (TryParseStatus(status, out var statusFilter))
            {
                query = query.Where(m => m.Status == statusFilter);
            }

            if (unitId is { } unit)
            {
                var unitMembershipIds = openTerms.Where(t => t.OrganizationUnitId == unit).Select(t => t.MembershipId).ToHashSet();
                query = query.Where(m => unitMembershipIds.Contains(m.Id));
            }

            var householdFilter = household?.Trim();
            if (string.Equals(householdFilter, "none", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(m => m.HouseholdId is null);
            }
            else if (Guid.TryParse(householdFilter, out var householdId))
            {
                query = query.Where(m => m.HouseholdId == householdId);
            }

            var openTermMembershipIds = openTerms.Select(t => t.MembershipId).ToHashSet();
            var rows = query
                .Select(m => (Membership: m, Person: people.GetValueOrDefault(m.PersonId)))
                .ToList();

            var term = search?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                rows = rows.Where(r => MatchesSearch(r.Membership, r.Person, term)).ToList();
            }

            if (TryParseGenderFilter(gender, out var genderFilter))
            {
                rows = rows.Where(r => string.Equals(
                    ParishRegistryInsights.NormalizeGender(r.Person?.Gender), genderFilter, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (TryParseAgeGroup(ageGroup, out var ageFilter))
            {
                rows = rows.Where(r => ParishRegistryInsights.GetAgeGroup(r.Person?.DateOfBirth, today) == ageFilter).ToList();
            }

            var descending = string.Equals(direction?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);
            var ordered = sort?.Trim().ToLowerInvariant() switch
            {
                "name" => descending
                    ? rows.OrderByDescending(r => r.Person?.FullName ?? string.Empty, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.Membership.MemberNumber)
                    : rows.OrderBy(r => r.Person?.FullName ?? string.Empty, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.Membership.MemberNumber),
                "joineddate" => descending
                    ? rows.OrderByDescending(r => r.Membership.JoinedDate).ThenBy(r => r.Membership.MemberNumber)
                    : rows.OrderBy(r => r.Membership.JoinedDate).ThenBy(r => r.Membership.MemberNumber),
                "status" => descending
                    ? rows.OrderByDescending(r => r.Membership.Status).ThenBy(r => r.Membership.MemberNumber)
                    : rows.OrderBy(r => r.Membership.Status).ThenBy(r => r.Membership.MemberNumber),
                _ => descending
                    ? rows.OrderByDescending(r => r.Membership.MemberNumber, StringComparer.OrdinalIgnoreCase)
                    : rows.OrderBy(r => r.Membership.MemberNumber, StringComparer.OrdinalIgnoreCase),
            };

            var pageNumber = Math.Max(page ?? 1, 1);
            var size = Math.Clamp(pageSize ?? 25, 1, 100);
            var total = rows.Count;
            var items = ordered
                .Skip((pageNumber - 1) * size)
                .Take(size)
                .Select(r => ParishWorkspaceSupport.ToDirectoryItem(
                    r.Membership,
                    r.Person,
                    r.Membership.HouseholdId is { } hid ? households.GetValueOrDefault(hid) : null,
                    openTermMembershipIds.Contains(r.Membership.Id),
                    calendar,
                    today))
                .ToList();

            return Results.Ok(new MemberDirectoryPage(total, pageNumber, size, items));
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);

        group.MapPost("/members", async (
            RegisterMemberRequest r,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            ICurrentUser user,
            IClock clock,
            IAuditLog audit,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId)
            {
                return Results.Unauthorized();
            }

            var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
            if (!ValidText(r.FullName, 400) || !OptionalText(r.FullNameAm, 400)
                || !OptionalText(r.Gender, 50) || !OptionalText(r.Phone, 50) || !OptionalText(r.Email, 256)
                || !OptionalText(r.NationalId, 50)
                || !OptionalText(r.ChristianName, 200) || !OptionalText(r.Notes, 2000)
                || !OptionalText(r.EducationLevel, 100) || !OptionalText(r.FieldOfStudy, 200)
                || !OptionalText(r.Occupation, 200) || !OptionalText(r.City, 100) || !OptionalText(r.SubCity, 100)
                || !OptionalText(r.Kebele, 100) || !OptionalText(r.SecondaryPhone, 50)
                || !OptionalText(r.BaptismLocation, 300) || !OptionalText(r.BaptismOfficiant, 200)
                || !Enum.IsDefined(r.MaritalStatus) || !Enum.IsDefined(r.Status) || !ValidEmail(r.Email))
            {
                return Invalid("Check the member details and try again.");
            }

            if (r.JoinedDate == default)
            {
                return Invalid("Select the joined date.");
            }

            if (r.DateOfBirth is { } dob && (dob > today || dob.Year < 1900))
            {
                return Invalid("Enter a valid date of birth.");
            }

            if (r.BaptismDate is { } baptismDateCheck)
            {
                if (baptismDateCheck > today)
                {
                    return Invalid("The baptism date cannot be in the future.");
                }

                if (r.DateOfBirth is { } birthCheck && baptismDateCheck < birthCheck)
                {
                    return Invalid("The baptism date cannot precede the date of birth.");
                }
            }

            if (r.Status == MembershipStatus.Active)
            {
                if (r.EndedDate is not null)
                {
                    return Invalid("An active membership cannot have an ended date.");
                }
            }
            else if (r.EndedDate is null || r.EndedDate < r.JoinedDate)
            {
                return Invalid("A non-active membership requires an ended date on or after the joined date.");
            }

            await LockWrites(db, ct);

            Person? existingPerson = null;
            var fullName = r.FullName.Trim();
            var phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
            var email = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();
            var nationalId = string.IsNullOrWhiteSpace(r.NationalId) ? null : r.NationalId.Trim();

            if (r.PersonId is { } personId)
            {
                existingPerson = await identityDb.People.FirstOrDefaultAsync(p => p.Id == personId, ct);
                if (existingPerson is null)
                {
                    return Invalid("The selected person was not found.");
                }

                if (nationalId is not null
                    && await identityDb.People.AnyAsync(p => p.Id != existingPerson.Id && p.NationalId == nationalId, ct))
                {
                    return Results.Conflict($"A member with National ID '{nationalId}' is already registered.");
                }

                existingPerson.FullName = fullName;
                if (r.FullNameAm is not null)
                {
                    existingPerson.FullNameAm = string.IsNullOrWhiteSpace(r.FullNameAm) ? null : r.FullNameAm.Trim();
                }

                if (r.Gender is not null)
                {
                    existingPerson.Gender = NormalizePersonGender(r.Gender);
                }

                if (r.DateOfBirth is not null)
                {
                    existingPerson.DateOfBirth = r.DateOfBirth;
                }

                if (r.Phone is not null)
                {
                    existingPerson.Phone = phone;
                }

                if (r.Email is not null)
                {
                    existingPerson.Email = email;
                }

                if (r.NationalId is not null)
                {
                    existingPerson.NationalId = nationalId;
                }
            }
            else
            {
                if (nationalId is null)
                {
                    return Invalid("National ID / Fayda number is required for a new member.");
                }

                if (await identityDb.People.AnyAsync(p => p.NationalId == nationalId, ct))
                {
                    return Results.Conflict($"A member with National ID '{nationalId}' is already registered.");
                }

                Person? duplicate = null;
                if (phone is not null)
                {
                    duplicate = await identityDb.People.FirstOrDefaultAsync(p => p.FullName == fullName && p.Phone == phone, ct);
                }
                else if (r.DateOfBirth is { } birthDate)
                {
                    duplicate = await identityDb.People.FirstOrDefaultAsync(p => p.FullName == fullName && p.DateOfBirth == birthDate, ct);
                }

                if (duplicate is not null)
                {
                    return Results.Conflict(
                        "A matching person record already exists. Select the existing person so a new member record is not duplicated.");
                }
            }

            if (r.Status == MembershipStatus.Active)
            {
                var personForMembership = existingPerson;
                var hasActive = personForMembership is not null
                    ? await db.Memberships.AnyAsync(x => x.PersonId == personForMembership.Id && x.Status == MembershipStatus.Active, ct)
                    : false;
                if (hasActive)
                {
                    return Results.Conflict("This person already has an active parish membership.");
                }
            }

            if (r.HouseholdId is { } householdId)
            {
                if (!await db.Households.AnyAsync(x => x.Id == householdId && x.IsActive, ct))
                {
                    return Invalid("Household not found.");
                }
            }

            Person? confessor = null;
            if (r.ConfessorPersonId is { } confessorId)
            {
                confessor = await identityDb.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == confessorId, ct);
                if (confessor is null)
                {
                    return Invalid("The selected confessor was not found.");
                }
            }

            var memberNumber = string.IsNullOrWhiteSpace(r.MemberNumber) ? null : r.MemberNumber.Trim();
            if (memberNumber is null)
            {
                var numberResult = await ParishRegistryHelpers.ReserveNumberAsync(
                    churchId, ParishDocumentTypes.Member, r.JoinedDate, platformDb, sequences,
                    async number => await db.Memberships.AnyAsync(x => x.MemberNumber == number, ct), ct);
                if (!numberResult.Ok)
                {
                    return Results.Problem(detail: numberResult.Error, statusCode: numberResult.StatusCode);
                }

                memberNumber = numberResult.Number!;
            }
            else if (memberNumber.Length > 50)
            {
                return Invalid("Member number must be at most 50 characters.");
            }

            if (await db.Memberships.AnyAsync(x => x.MemberNumber == memberNumber, ct))
            {
                return Results.Conflict("Member number already exists.");
            }

            var person = existingPerson;
            var personCreated = false;
            if (person is null)
            {
                string code;
                do
                {
                    code = "PM-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
                }
                while (await identityDb.People.AnyAsync(p => p.Code == code, ct));

                var (firstName, fatherName, grandfatherName, _) = ParishRegistryHelpers.SplitName(fullName);
                person = new Person
                {
                    Code = code,
                    FirstName = firstName,
                    FatherName = fatherName,
                    GrandfatherName = grandfatherName,
                    FullName = fullName,
                    FullNameAm = string.IsNullOrWhiteSpace(r.FullNameAm) ? null : r.FullNameAm.Trim(),
                    Phone = phone,
                    Email = email,
                    NationalId = nationalId,
                    DateOfBirth = r.DateOfBirth,
                    Gender = NormalizePersonGender(r.Gender),
                };
                identityDb.People.Add(person);
                personCreated = true;
            }

            if (confessor is not null && confessor.Id == person.Id)
            {
                return Invalid("A member cannot be assigned as their own confessor.");
            }

            if (r.HouseholdId is { } targetHouseholdId)
            {
                var existingHouseholdMember = await db.HouseholdMembers.FirstOrDefaultAsync(x => x.PersonId == person.Id, ct);
                if (existingHouseholdMember is null)
                {
                    db.HouseholdMembers.Add(new HouseholdMember
                    {
                        HouseholdId = targetHouseholdId,
                        PersonId = person.Id,
                        Relationship = HouseholdRelationship.Other,
                    });
                }
                else if (existingHouseholdMember.HouseholdId != targetHouseholdId)
                {
                    return Results.Conflict("This person is already assigned to another household. Remove them from that household first.");
                }
            }

            var membership = new ParishMembership
            {
                PersonId = person.Id,
                HouseholdId = r.HouseholdId,
                MemberNumber = memberNumber,
                Status = r.Status,
                JoinedDate = r.JoinedDate,
                EndedDate = r.EndedDate,
                Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim(),
            };
            db.Memberships.Add(membership);
            db.MembershipStatusEntries.Add(new MembershipStatusEntry
            {
                MembershipId = membership.Id,
                Status = membership.Status,
                EffectiveDate = membership.Status == MembershipStatus.Active ? membership.JoinedDate : membership.EndedDate!.Value,
                Reason = "Initial registration",
            });

            var profile = await db.MemberProfiles.FirstOrDefaultAsync(p => p.PersonId == person.Id, ct);
            if (profile is null)
            {
                profile = new ParishMemberProfile { PersonId = person.Id };
                db.MemberProfiles.Add(profile);
            }

            profile.ChristianName = string.IsNullOrWhiteSpace(r.ChristianName) ? profile.ChristianName : r.ChristianName.Trim();
            if (r.MaritalStatus != MaritalStatus.Unknown)
            {
                profile.MaritalStatus = r.MaritalStatus;
            }

            if (confessor is not null)
            {
                profile.ConfessorPersonId = confessor.Id;
                profile.ConfessorName = confessor.FullName;
            }

            profile.EducationLevel = string.IsNullOrWhiteSpace(r.EducationLevel) ? profile.EducationLevel : r.EducationLevel.Trim();
            profile.FieldOfStudy = string.IsNullOrWhiteSpace(r.FieldOfStudy) ? profile.FieldOfStudy : r.FieldOfStudy.Trim();
            profile.Occupation = string.IsNullOrWhiteSpace(r.Occupation) ? profile.Occupation : r.Occupation.Trim();
            profile.City = string.IsNullOrWhiteSpace(r.City) ? profile.City : r.City.Trim();
            profile.SubCity = string.IsNullOrWhiteSpace(r.SubCity) ? profile.SubCity : r.SubCity.Trim();
            profile.Kebele = string.IsNullOrWhiteSpace(r.Kebele) ? profile.Kebele : r.Kebele.Trim();
            profile.SecondaryPhone = string.IsNullOrWhiteSpace(r.SecondaryPhone) ? profile.SecondaryPhone : r.SecondaryPhone.Trim();

            SacramentRegisterEntry? baptismEntry = null;
            if (r.BaptismDate is { } baptismDate)
            {
                var baptismNumber = await ParishRegistryHelpers.ReserveNumberAsync(
                    churchId, ParishDocumentTypes.Baptism, baptismDate, platformDb, sequences,
                    async number => await db.SacramentEntries.AnyAsync(x => x.EntryNumber == number, ct), ct);
                if (!baptismNumber.Ok)
                {
                    return Results.Problem(detail: baptismNumber.Error, statusCode: baptismNumber.StatusCode);
                }

                baptismEntry = new SacramentRegisterEntry
                {
                    EntryNumber = baptismNumber.Number!,
                    Type = SacramentType.Baptism,
                    PersonId = person.Id,
                    HouseholdId = r.HouseholdId,
                    EventDate = baptismDate,
                    Location = string.IsNullOrWhiteSpace(r.BaptismLocation) ? null : r.BaptismLocation.Trim(),
                    Officiant = string.IsNullOrWhiteSpace(r.BaptismOfficiant) ? null : r.BaptismOfficiant.Trim(),
                    ChristianName = string.IsNullOrWhiteSpace(r.ChristianName) ? null : r.ChristianName.Trim(),
                    ConfessorPersonId = confessor?.Id,
                    ConfessorName = confessor?.FullName,
                    ContactPhone = phone,
                    Notes = "Recorded with member registration",
                };
                db.SacramentEntries.Add(baptismEntry);
                if (r.DateOfBirth is { } birthDateForBaptism)
                {
                    db.BaptismDetails.Add(new BaptismRegisterDetail
                    {
                        SacramentEntryId = baptismEntry.Id,
                        BirthDate = birthDateForBaptism,
                    });
                }
            }

            await identityDb.SaveChangesAsync(ct);
            await db.SaveChangesAsync(ct);

            await audit.WriteAsync(new AuditRecord(
                "Created", "ParishMembership", membership.Id.ToString(), churchId, user.UserId, user.UserName,
                null,
                ParishRegistryAuditJson.Serialize(new
                {
                    memberNumber = membership.MemberNumber,
                    fullName,
                    status = membership.Status.ToString(),
                    joinedDate = membership.JoinedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                })), ct);

            if (personCreated)
            {
                await audit.WriteAsync(new AuditRecord(
                    "Created", "Person", person.Id.ToString(), churchId, user.UserId, user.UserName,
                    null,
                    ParishRegistryAuditJson.Serialize(new { fullName, phone, nationalId })), ct);
            }

            if (baptismEntry is not null)
            {
                await audit.WriteAsync(new AuditRecord(
                    "Created", "SacramentRegisterEntry", baptismEntry.Id.ToString(), churchId, user.UserId, user.UserName,
                    null,
                    ParishRegistryAuditJson.Serialize(new
                    {
                        entryNumber = baptismEntry.EntryNumber,
                        type = baptismEntry.Type.ToString(),
                        eventDate = baptismEntry.EventDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        recordedWithRegistration = true,
                    })), ct);
            }

            return Results.Created(
                $"/api/parish-registry/members/{membership.Id}/overview",
                new RegisterMemberResult(membership.Id, person.Id, membership.MemberNumber, fullName));
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Create);

        group.MapGet("/members/{membershipId:guid}/overview", async (
            Guid membershipId,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            OrganizationDbContext organizationDb,
            AuditDbContext auditDb,
            IEthiopianCalendar calendar,
            IClock clock,
            CancellationToken ct) =>
        {
            var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
            var membership = await db.Memberships.AsNoTracking().FirstOrDefaultAsync(m => m.Id == membershipId, ct);
            if (membership is null)
            {
                return Results.NotFound();
            }

            var person = await identityDb.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == membership.PersonId, ct);
            var profile = await db.MemberProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.PersonId == membership.PersonId, ct);
            var household = membership.HouseholdId is { } householdId
                ? await db.Households.AsNoTracking().FirstOrDefaultAsync(h => h.Id == householdId, ct)
                : null;

            var householdMembers = household is null
                ? new List<HouseholdMember>()
                : await db.HouseholdMembers.AsNoTracking().Where(m => m.HouseholdId == household.Id).ToListAsync(ct);
            var householdPersonIds = householdMembers.Select(m => m.PersonId).ToList();
            if (household?.HeadOfHouseholdPersonId is { } headPersonId)
            {
                householdPersonIds.Add(headPersonId);
            }

            var householdPeople = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, householdPersonIds, ct);
            var householdActiveMemberships = householdPersonIds.Count == 0
                ? new List<ParishMembership>()
                : await db.Memberships.AsNoTracking()
                    .Where(m => householdPersonIds.Contains(m.PersonId) && m.Status == MembershipStatus.Active)
                    .ToListAsync(ct);

            var headName = household?.HeadOfHouseholdPersonId is { } headId
                ? householdPeople.GetValueOrDefault(headId)?.FullName
                : null;

            var householdDto = household is null
                ? null
                : new HouseholdDetailDto(
                    household.Id, household.HouseholdNumber, household.Name, household.HeadOfHouseholdPersonId, headName,
                    household.Address, household.City, household.SubCity, household.Kebele, household.Phone, household.IsActive);

            var householdMemberDtos = householdMembers
                .Select(m =>
                {
                    var memberPerson = householdPeople.GetValueOrDefault(m.PersonId);
                    var activeMembership = householdActiveMemberships.FirstOrDefault(x => x.PersonId == m.PersonId);
                    return new HouseholdMemberSummaryDto(
                        m.Id, m.PersonId, memberPerson?.FullName ?? "Unknown person", memberPerson?.FullNameAm,
                        memberPerson?.Phone, m.Relationship,
                        household?.HeadOfHouseholdPersonId == m.PersonId,
                        activeMembership?.MemberNumber, activeMembership?.Status);
                })
                .OrderByDescending(m => m.IsHead)
                .ThenBy(m => m.Relationship)
                .ToList();

            Person? confessorPerson = profile?.ConfessorPersonId is { } confessorId
                ? await identityDb.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == confessorId, ct)
                : null;
            var confessorName = confessorPerson?.FullName ?? profile?.ConfessorName;
            var confessorDto = string.IsNullOrWhiteSpace(confessorName) && profile?.ConfessorPersonId is null
                ? null
                : new ConfessorSummaryDto(profile?.ConfessorPersonId ?? confessorPerson?.Id, confessorName, confessorPerson?.Phone);

            var sacramentEntries = await db.SacramentEntries.AsNoTracking()
                .Where(e => e.PersonId == membership.PersonId)
                .OrderByDescending(e => e.EventDate)
                .ToListAsync(ct);
            var sacramentResponses = await ParishWorkspaceSupport.LoadSacramentResponsesAsync(db, calendar, sacramentEntries, ct);
            var sacraments = sacramentEntries.Select(e => sacramentResponses[e.Id]).ToList();

            var history = await db.MembershipStatusEntries.AsNoTracking()
                .Where(e => e.MembershipId == membership.Id)
                .OrderBy(e => e.EffectiveDate)
                .ThenBy(e => e.CreatedAtUtc)
                .ToListAsync(ct);

            var terms = await db.MembershipUnitTerms.AsNoTracking()
                .Where(t => t.MembershipId == membership.Id)
                .OrderBy(t => t.StartDate)
                .ToListAsync(ct);
            var unitIds = terms.Select(t => t.OrganizationUnitId).Distinct().ToList();
            var units = unitIds.Count == 0
                ? new Dictionary<Guid, OrganizationUnit>()
                : await organizationDb.OrganizationUnits.AsNoTracking()
                    .Where(u => unitIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, ct);

            var otherMemberships = await db.Memberships.AsNoTracking()
                .Where(m => m.PersonId == membership.PersonId && m.Id != membership.Id)
                .OrderBy(m => m.JoinedDate)
                .ThenBy(m => m.CreatedAtUtc)
                .ToListAsync(ct);

            var entityIds = new List<string> { membership.Id.ToString(), membership.PersonId.ToString() };
            if (profile is not null)
            {
                entityIds.Add(profile.Id.ToString());
            }

            entityIds.AddRange(householdMembers.Select(m => m.Id.ToString()));
            entityIds.AddRange(terms.Select(t => t.Id.ToString()));
            entityIds.AddRange(sacramentEntries.Select(e => e.Id.ToString()));

            var auditRows = await auditDb.AuditEntries.AsNoTracking()
                .Where(a => entityIds.Contains(a.EntityId))
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(40)
                .Select(a => new { a.Id, a.Action, a.EntityName, a.ActorUserName, a.NewValues, a.OccurredAtUtc })
                .ToListAsync(ct);
            var activity = auditRows
                .Select(a => new MemberActivityDto(
                    a.Id, a.Action, a.EntityName, a.ActorUserName,
                    ParishWorkspaceSupport.BuildActivitySummary(a.EntityName, a.Action, a.NewValues),
                    a.OccurredAtUtc))
                .ToList();

            // Confessor changes are stored on the profile audit entries as append-only history. They are
            // queried separately from the recent-activity window so older assignments are never cut off.
            var confessorHistory = new List<ConfessorHistoryItemDto>();
            if (profile is not null)
            {
                var profileIdText = profile.Id.ToString();
                var confessorRows = await auditDb.AuditEntries.AsNoTracking()
                    .Where(a => a.EntityId == profileIdText
                        && a.EntityName == "ParishMemberProfile"
                        && a.Action.StartsWith("Confessor"))
                    .OrderByDescending(a => a.OccurredAtUtc)
                    .Take(50)
                    .Select(a => new { a.Id, a.Action, a.ActorUserName, a.OldValues, a.NewValues, a.OccurredAtUtc })
                    .ToListAsync(ct);
                confessorHistory = confessorRows
                    .Select(a =>
                    {
                        var change = ParishRegistryInsights.ReadConfessorChange(a.OldValues, a.NewValues);
                        return new ConfessorHistoryItemDto(
                            a.Id, a.Action, change.FromName, change.FromPersonId, change.ToName, change.ToPersonId,
                            a.ActorUserName, a.OccurredAtUtc);
                    })
                    .ToList();
            }

            var memberItem = ParishWorkspaceSupport.ToDirectoryItem(
                membership, person, household, terms.Any(t => t.EndDate is null), calendar, today);

            var personDto = person is null
                ? null
                : new PersonDetailDto(
                    person.Id, person.Code, person.FullName, person.FullNameAm, person.Gender, person.DateOfBirth,
                    person.Phone, person.Email, person.NationalId, person.IsActive,
                    ParishRegistryInsights.GetAgeYears(person.DateOfBirth, today),
                    ParishRegistryInsights.Label(ParishRegistryInsights.GetAgeGroup(person.DateOfBirth, today)));

            return Results.Ok(new MemberOverviewResponse(
                Member: memberItem,
                Person: personDto,
                Profile: profile is null ? null : ParishWorkspaceSupport.ToProfileDto(profile),
                Household: householdDto,
                HouseholdMembers: householdMemberDtos,
                Confessor: confessorDto,
                Sacraments: sacraments,
                MembershipHistory: history.Select(e => new MemberStatusHistoryDto(
                    e.Id, e.Status, e.EffectiveDate,
                    ParishRegistryHelpers.ToDualDate(e.EffectiveDate, calendar),
                    e.Reason, e.CreatedAtUtc)).ToList(),
                UnitAssignments: terms.Select(t =>
                {
                    var unit = units.GetValueOrDefault(t.OrganizationUnitId);
                    return new MemberUnitAssignmentDto(
                        t.Id, t.OrganizationUnitId, unit?.Code ?? string.Empty, unit?.Name ?? "Unknown unit",
                        unit?.NameAm, t.StartDate, t.EndDate, t.EndDate is null);
                }).ToList(),
                OtherMemberships: otherMemberships.Select(m => new MemberRecordDto(
                    m.Id, m.MemberNumber, m.Status, m.JoinedDate, m.EndedDate)).ToList(),
                Activity: activity,
                ConfessorHistory: confessorHistory));
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);

        group.MapPut("/members/{membershipId:guid}/person", async (
            Guid membershipId,
            UpdateMemberPersonRequest r,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            ICurrentUser user,
            IClock clock,
            IAuditLog audit,
            CancellationToken ct) =>
        {
            if (!ValidText(r.FullName, 400) || !OptionalText(r.FullNameAm, 400) || !OptionalText(r.Gender, 50)
                || !OptionalText(r.Phone, 50) || !OptionalText(r.Email, 256) || !OptionalText(r.NationalId, 50) || !ValidEmail(r.Email))
            {
                return Invalid("Check the personal details and try again.");
            }

            var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
            if (r.DateOfBirth is { } dobCheck && (dobCheck > today || dobCheck.Year < 1900))
            {
                return Invalid("Enter a valid date of birth.");
            }

            await LockWrites(db, ct);
            var membership = await db.Memberships.AsNoTracking().FirstOrDefaultAsync(m => m.Id == membershipId, ct);
            if (membership is null)
            {
                return Results.NotFound();
            }

            var person = await identityDb.People.FirstOrDefaultAsync(p => p.Id == membership.PersonId, ct);
            if (person is null)
            {
                return Invalid("The person record for this membership was not found.");
            }

            var updatedNationalId = r.NationalId is null
                ? person.NationalId
                : string.IsNullOrWhiteSpace(r.NationalId) ? null : r.NationalId.Trim();
            if (updatedNationalId is not null
                && await identityDb.People.AnyAsync(p => p.Id != person.Id && p.NationalId == updatedNationalId, ct))
            {
                return Results.Conflict($"A member with National ID '{updatedNationalId}' is already registered.");
            }

            var oldValues = ParishRegistryAuditJson.Serialize(new
            {
                fullName = person.FullName,
                fullNameAm = person.FullNameAm,
                gender = person.Gender,
                dateOfBirth = person.DateOfBirth?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                phone = person.Phone,
                email = person.Email,
                nationalId = person.NationalId,
            });

            var fullName = r.FullName.Trim();
            var (firstName, fatherName, grandfatherName, _) = ParishRegistryHelpers.SplitName(fullName);
            person.FirstName = firstName;
            person.FatherName = fatherName;
            person.GrandfatherName = grandfatherName;
            person.FullName = fullName;
            person.FullNameAm = string.IsNullOrWhiteSpace(r.FullNameAm) ? null : r.FullNameAm.Trim();
            person.Gender = NormalizePersonGender(r.Gender);
            person.DateOfBirth = r.DateOfBirth;
            person.Phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
            person.Email = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();
            person.NationalId = updatedNationalId;

            await identityDb.SaveChangesAsync(ct);

            // Profiles keep a copy of the confessor's name; refresh it when that person's name changes.
            var confessorProfiles = await db.MemberProfiles
                .Where(p => p.ConfessorPersonId == person.Id)
                .ToListAsync(ct);
            if (confessorProfiles.Count > 0)
            {
                foreach (var confessorProfile in confessorProfiles)
                {
                    confessorProfile.ConfessorName = person.FullName;
                }

                await db.SaveChangesAsync(ct);
            }

            await audit.WriteAsync(new AuditRecord(
                "Updated", "Person", person.Id.ToString(), user.ChurchId, user.UserId, user.UserName,
                oldValues,
                ParishRegistryAuditJson.Serialize(new
                {
                    fullName = person.FullName,
                    fullNameAm = person.FullNameAm,
                    gender = person.Gender,
                    dateOfBirth = person.DateOfBirth?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    phone = person.Phone,
                    email = person.Email,
                    nationalId = person.NationalId,
                })), ct);

            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Edit);

        group.MapDelete("/members/{membershipId:guid}", async (
            Guid membershipId,
            ParishRegistryDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId)
            {
                return Results.Unauthorized();
            }

            await LockWrites(db, ct);
            var membership = await db.Memberships.FirstOrDefaultAsync(m => m.Id == membershipId, ct);
            if (membership is null)
            {
                return Results.NotFound();
            }

            var personId = membership.PersonId;
            var memberNumber = membership.MemberNumber;
            var status = membership.Status;

            // Remove child rows with Restrict foreign keys before removing the membership.
            db.MembershipStatusEntries.RemoveRange(
                await db.MembershipStatusEntries.Where(e => e.MembershipId == membershipId).ToListAsync(ct));
            db.MembershipUnitTerms.RemoveRange(
                await db.MembershipUnitTerms.Where(t => t.MembershipId == membershipId).ToListAsync(ct));
            db.Memberships.Remove(membership);

            var hasOtherMembership = await db.Memberships.AnyAsync(m => m.Id != membershipId && m.PersonId == personId, ct);
            if (!hasOtherMembership)
            {
                var householdLinks = await db.HouseholdMembers.Where(h => h.PersonId == personId).ToListAsync(ct);
                if (householdLinks.Count > 0)
                {
                    db.HouseholdMembers.RemoveRange(householdLinks);
                }

                var headedHouseholds = await db.Households.Where(h => h.HeadOfHouseholdPersonId == personId).ToListAsync(ct);
                foreach (var household in headedHouseholds)
                {
                    household.HeadOfHouseholdPersonId = null;
                }

                var referencedInSacraments =
                    await db.SacramentEntries.AnyAsync(e =>
                        e.PersonId == personId || e.RelatedPersonId == personId || e.ConfessorPersonId == personId, ct)
                    || await db.BaptismDetails.AnyAsync(d => d.MotherPersonId == personId, ct);

                if (!referencedInSacraments)
                {
                    db.MemberProfiles.RemoveRange(await db.MemberProfiles.Where(p => p.PersonId == personId).ToListAsync(ct));
                    db.People.RemoveRange(await db.People.Where(p => p.Id == personId).ToListAsync(ct));
                }
            }

            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord(
                "Deleted", "ParishMembership", membershipId.ToString(), churchId, user.UserId, user.UserName,
                ParishRegistryAuditJson.Serialize(new
                {
                    memberNumber,
                    personId,
                    status = status.ToString(),
                }),
                null), ct);

            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Delete);
    }

    // ---------------------------------------------------------------- Confessors

    private static void MapConfessors(RouteGroupBuilder group)
    {
        group.MapGet("/confessors", async (
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            CancellationToken ct) =>
        {
            var memberships = await db.Memberships.AsNoTracking()
                .Where(m => m.Status == MembershipStatus.Active)
                .ToListAsync(ct);
            var memberPersonIds = memberships.Select(m => m.PersonId).ToList();
            var people = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, memberPersonIds, ct);
            var profiles = await db.MemberProfiles.AsNoTracking().ToListAsync(ct);
            var profileByPerson = profiles.ToDictionary(p => p.PersonId);

            var assignments = new List<ConfessorAssignmentDto>();
            var unassigned = new List<UnassignedMemberDto>();

            foreach (var membership in memberships.OrderBy(m => m.MemberNumber, StringComparer.OrdinalIgnoreCase))
            {
                var memberPerson = people.GetValueOrDefault(membership.PersonId);
                var memberName = memberPerson?.FullName ?? "Unknown person";
                var hasProfile = profileByPerson.TryGetValue(membership.PersonId, out var profile);
                var hasConfessor = hasProfile && (profile!.ConfessorPersonId is not null || !string.IsNullOrWhiteSpace(profile.ConfessorName));

                if (hasConfessor)
                {
                    assignments.Add(new ConfessorAssignmentDto(
                        membership.Id, membership.PersonId, memberName, membership.MemberNumber, membership.Status,
                        profile!.ConfessorPersonId, profile.ConfessorName,
                        profile.ModifiedAtUtc ?? profile.CreatedAtUtc));
                }
                else
                {
                    unassigned.Add(new UnassignedMemberDto(
                        membership.Id, membership.PersonId, membership.MemberNumber, memberName, membership.JoinedDate));
                }
            }

            var confessorPersonIds = assignments
                .Where(a => a.ConfessorPersonId is not null)
                .Select(a => a.ConfessorPersonId!.Value)
                .Distinct()
                .ToList();
            var confessorPeople = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, confessorPersonIds, ct);

            var confessorOptions = assignments
                .GroupBy(a => a.ConfessorPersonId is { } id ? id.ToString() : $"{a.ConfessorName}")
                .Select(group =>
                {
                    var first = group.First();
                    var person = first.ConfessorPersonId is { } id ? confessorPeople.GetValueOrDefault(id) : null;
                    return new ConfessorOptionDto(
                        first.ConfessorPersonId,
                        person?.FullName ?? first.ConfessorName ?? "Unnamed confessor",
                        person?.Phone,
                        group.Count());
                })
                .OrderByDescending(o => o.AssignedMemberCount)
                .ThenBy(o => o.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Results.Ok(new ConfessorDirectoryResponse(confessorOptions, assignments, unassigned));
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);

        group.MapPut("/members/{membershipId:guid}/confessor", async (
            Guid membershipId,
            AssignConfessorRequest r,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (!OptionalText(r.ConfessorName, 200))
            {
                return Invalid("Confessor name must be at most 200 characters.");
            }

            await LockWrites(db, ct);
            var membership = await db.Memberships.AsNoTracking().FirstOrDefaultAsync(m => m.Id == membershipId, ct);
            if (membership is null)
            {
                return Results.NotFound();
            }

            Guid? newPersonId = r.ConfessorPersonId;
            string? newName = null;
            if (newPersonId is { } confessorId)
            {
                if (confessorId == membership.PersonId)
                {
                    return Invalid("A member cannot be assigned as their own confessor.");
                }

                var confessor = await identityDb.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == confessorId, ct);
                if (confessor is null)
                {
                    return Invalid("The selected confessor was not found.");
                }

                newName = confessor.FullName;
            }
            else if (!string.IsNullOrWhiteSpace(r.ConfessorName))
            {
                newName = r.ConfessorName.Trim();
            }

            var profile = await db.MemberProfiles.FirstOrDefaultAsync(p => p.PersonId == membership.PersonId, ct);
            if (profile is null)
            {
                if (newPersonId is null && newName is null)
                {
                    return Results.NoContent();
                }

                profile = new ParishMemberProfile { PersonId = membership.PersonId };
                db.MemberProfiles.Add(profile);
            }

            var oldPersonId = profile.ConfessorPersonId;
            var oldName = profile.ConfessorName;
            var hadAssignment = oldPersonId is not null || !string.IsNullOrWhiteSpace(oldName);
            var hasAssignment = newPersonId is not null || !string.IsNullOrWhiteSpace(newName);
            if (oldPersonId == newPersonId && string.Equals(oldName, newName, StringComparison.Ordinal))
            {
                return Results.NoContent();
            }

            profile.ConfessorPersonId = newPersonId;
            profile.ConfessorName = newName;
            await db.SaveChangesAsync(ct);

            var action = hadAssignment && hasAssignment ? "ConfessorChanged"
                : hasAssignment ? "ConfessorAssigned"
                : "ConfessorCleared";
            await audit.WriteAsync(new AuditRecord(
                action, "ParishMemberProfile", profile.Id.ToString(), user.ChurchId, user.UserId, user.UserName,
                ParishRegistryAuditJson.Serialize(new { confessorPersonId = oldPersonId, confessorName = oldName }),
                ParishRegistryAuditJson.Serialize(new { confessorPersonId = newPersonId, confessorName = newName })
                ), ct);

            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Edit);
    }

    // ---------------------------------------------------------------- Households

    private static void MapHouseholds(RouteGroupBuilder group)
    {
        group.MapGet("/households/{id:guid}", async (
            Guid id,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            CancellationToken ct) =>
        {
            var household = await db.Households.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id, ct);
            if (household is null)
            {
                return Results.NotFound();
            }

            var members = await db.HouseholdMembers.AsNoTracking().Where(m => m.HouseholdId == id).ToListAsync(ct);
            var personIds = members.Select(m => m.PersonId).ToList();
            if (household.HeadOfHouseholdPersonId is { } headId)
            {
                personIds.Add(headId);
            }

            var people = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, personIds, ct);
            var activeMemberships = personIds.Count == 0
                ? new List<ParishMembership>()
                : await db.Memberships.AsNoTracking()
                    .Where(m => personIds.Contains(m.PersonId) && m.Status == MembershipStatus.Active)
                    .ToListAsync(ct);

            var headName = household.HeadOfHouseholdPersonId is { } head
                ? people.GetValueOrDefault(head)?.FullName
                : null;

            var memberDtos = members
                .Select(m =>
                {
                    var person = people.GetValueOrDefault(m.PersonId);
                    var activeMembership = activeMemberships.FirstOrDefault(x => x.PersonId == m.PersonId);
                    return new HouseholdMemberSummaryDto(
                        m.Id, m.PersonId, person?.FullName ?? "Unknown person", person?.FullNameAm, person?.Phone,
                        m.Relationship, household.HeadOfHouseholdPersonId == m.PersonId,
                        activeMembership?.MemberNumber, activeMembership?.Status);
                })
                .OrderByDescending(m => m.IsHead)
                .ThenBy(m => m.Relationship)
                .ToList();

            return Results.Ok(new HouseholdDetailResponse(
                new HouseholdDetailDto(
                    household.Id, household.HouseholdNumber, household.Name, household.HeadOfHouseholdPersonId, headName,
                    household.Address, household.City, household.SubCity, household.Kebele, household.Phone, household.IsActive),
                memberDtos));
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.View);

        group.MapPut("/households/{id:guid}/members/{householdMemberId:guid}", async (
            Guid id,
            Guid householdMemberId,
            UpdateHouseholdMemberRequest r,
            ParishRegistryDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (!Enum.IsDefined(r.Relationship))
            {
                return Invalid("Select a valid relationship.");
            }

            await LockWrites(db, ct);
            var member = await db.HouseholdMembers.FirstOrDefaultAsync(m => m.Id == householdMemberId && m.HouseholdId == id, ct);
            if (member is null)
            {
                return Results.NotFound();
            }

            var oldRelationship = member.Relationship;
            if (oldRelationship == r.Relationship)
            {
                return Results.NoContent();
            }

            member.Relationship = r.Relationship;
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord(
                "Updated", "HouseholdMember", member.Id.ToString(), user.ChurchId, user.UserId, user.UserName,
                ParishRegistryAuditJson.Serialize(new { relationship = oldRelationship.ToString() }),
                ParishRegistryAuditJson.Serialize(new { relationship = r.Relationship.ToString() })
                ), ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Edit);

        group.MapDelete("/households/{id:guid}/members/{householdMemberId:guid}", async (
            Guid id,
            Guid householdMemberId,
            ParishRegistryDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            await LockWrites(db, ct);
            var member = await db.HouseholdMembers.FirstOrDefaultAsync(m => m.Id == householdMemberId && m.HouseholdId == id, ct);
            if (member is null)
            {
                return Results.NotFound();
            }

            var household = await db.Households.FirstOrDefaultAsync(h => h.Id == id, ct);
            if (household is not null && household.HeadOfHouseholdPersonId == member.PersonId)
            {
                household.HeadOfHouseholdPersonId = null;
            }

            var linkedMemberships = await db.Memberships
                .Where(m => m.PersonId == member.PersonId && m.HouseholdId == id)
                .ToListAsync(ct);
            foreach (var linked in linkedMemberships)
            {
                linked.HouseholdId = null;
            }

            db.HouseholdMembers.Remove(member);
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord(
                "Removed", "HouseholdMember", member.Id.ToString(), user.ChurchId, user.UserId, user.UserName,
                ParishRegistryAuditJson.Serialize(new { householdId = id, personId = member.PersonId, relationship = member.Relationship.ToString() }),
                null
                ), ct);

            return Results.NoContent();
        }).RequirePermission(WellKnownPages.ParishHouseholds, PermissionAction.Edit);
    }

    // ---------------------------------------------------------------- Sacraments

    private static void MapSacraments(RouteGroupBuilder group)
    {
        group.MapGet("/sacraments/{id:guid}", async (
            Guid id,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            IEthiopianCalendar calendar,
            CancellationToken ct) =>
        {
            var entry = await db.SacramentEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entry is null)
            {
                return Results.NotFound();
            }

            var corrections = await db.SacramentEntries.AsNoTracking()
                .Where(e => e.CorrectsEntryId == id)
                .OrderBy(e => e.CreatedAtUtc)
                .ToListAsync(ct);
            var original = entry.CorrectsEntryId is { } originalId
                ? await db.SacramentEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == originalId, ct)
                : null;

            var allEntries = new List<SacramentRegisterEntry> { entry };
            allEntries.AddRange(corrections);
            if (original is not null)
            {
                allEntries.Add(original);
            }

            var responses = await ParishWorkspaceSupport.LoadSacramentResponsesAsync(db, calendar, allEntries, ct);
            var personIds = allEntries
                .SelectMany(e => e.RelatedPersonId is { } related ? new[] { e.PersonId, related } : new[] { e.PersonId })
                .Distinct()
                .ToList();
            var people = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, personIds, ct);
            SacramentEntryResponse WithNames(SacramentEntryResponse response)
            {
                var source = allEntries.First(e => e.Id == response.Id);
                return response with
                {
                    PersonName = people.GetValueOrDefault(source.PersonId)?.FullName,
                    RelatedPersonName = source.RelatedPersonId is { } relatedId
                        ? people.GetValueOrDefault(relatedId)?.FullName
                        : null,
                };
            }

            return Results.Ok(new SacramentEntryDetailResponse(
                WithNames(responses[entry.Id]),
                original is null ? null : WithNames(responses[original.Id]),
                corrections.Select(c => WithNames(responses[c.Id])).ToList()));
        }).RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.View);
    }

    // ---------------------------------------------------------------- Reports

    private static void MapReports(RouteGroupBuilder group)
    {
        group.MapGet("/reports", async (
            string? report,
            DateOnly? from,
            DateOnly? to,
            ParishRegistryDbContext db,
            IdentityDbContext identityDb,
            OrganizationDbContext organizationDb,
            IClock clock,
            CancellationToken ct) =>
        {
            if (from is { } start && to is { } end && start > end)
            {
                return Invalid("The start date must be on or before the end date.");
            }

            var result = await BuildReportAsync(report, from, to, db, identityDb, organizationDb, clock, ct);
            return result is null
                ? Invalid("Unknown report type.")
                : Results.Ok(result);
        }).RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View);
    }

    private static async Task<ParishReportResponse?> BuildReportAsync(
        string? reportKey,
        DateOnly? from,
        DateOnly? to,
        ParishRegistryDbContext db,
        IdentityDbContext identityDb,
        OrganizationDbContext organizationDb,
        IClock clock,
        CancellationToken ct)
    {
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var key = string.IsNullOrWhiteSpace(reportKey) ? "registrations" : reportKey.Trim().ToLowerInvariant();
        string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string FormatShare(int count, int total) => total == 0
            ? "0%"
            : (count * 100d / total).ToString("0.0", CultureInfo.InvariantCulture) + "%";

        var memberships = await db.Memberships.AsNoTracking().ToListAsync(ct);
        var people = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, memberships.Select(m => m.PersonId), ct);

        switch (key)
        {
            case "registrations":
            {
                var start = from ?? (memberships.Count == 0 ? today : memberships.Min(m => m.JoinedDate));
                var end = to ?? today;
                if (start > end)
                {
                    start = end;
                }

                var inRange = memberships.Where(m => m.JoinedDate >= start && m.JoinedDate <= end).ToList();
                var rows = new List<IReadOnlyList<string>>();
                var monthCount = 0;
                for (var cursor = new DateOnly(start.Year, start.Month, 1); cursor <= end && monthCount < 240; cursor = cursor.AddMonths(1))
                {
                    var count = inRange.Count(m => m.JoinedDate.Year == cursor.Year && m.JoinedDate.Month == cursor.Month);
                    rows.Add(new[] { cursor.ToString("yyyy-MM", CultureInfo.InvariantCulture), count.ToString(CultureInfo.InvariantCulture) });
                    monthCount++;
                }

                return new ParishReportResponse(
                    key,
                    "Member registration report",
                    "Parish memberships registered per month in the selected period, based on joined date.",
                    from is null && to is null ? "All time" : $"{FormatDate(start)} to {FormatDate(end)}",
                    new[] { "Month", "Registered members" },
                    rows,
                    new[]
                    {
                        new ReportMetricDto("Registered in period", inRange.Count.ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Active today", inRange.Count(m => m.Status == MembershipStatus.Active).ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Months covered", monthCount.ToString(CultureInfo.InvariantCulture)),
                    },
                    now);
            }

            case "membership-status":
            {
                var total = memberships.Count;
                var rows = Enum.GetValues<MembershipStatus>()
                    .Select(status =>
                    {
                        var count = memberships.Count(m => m.Status == status);
                        return (IReadOnlyList<string>)new[]
                        {
                            status.ToString(),
                            count.ToString(CultureInfo.InvariantCulture),
                            FormatShare(count, total),
                        };
                    })
                    .ToList();

                return new ParishReportResponse(
                    key,
                    "Membership status report",
                    "Current membership status distribution across all parish membership records.",
                    "Current records",
                    new[] { "Status", "Members", "Share" },
                    rows,
                    new[]
                    {
                        new ReportMetricDto("Total records", total.ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Active", memberships.Count(m => m.Status == MembershipStatus.Active).ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Inactive or closed", memberships.Count(m => m.Status != MembershipStatus.Active).ToString(CultureInfo.InvariantCulture)),
                    },
                    now);
            }

            case "gender":
            {
                var distinctPeople = memberships.Select(m => m.PersonId).Distinct()
                    .Select(id => people.GetValueOrDefault(id))
                    .Where(p => p is not null)
                    .Select(p => p!)
                    .ToList();
                var total = distinctPeople.Count;
                var rows = new[] { "Male", "Female", "Unknown" }
                    .Select(gender =>
                    {
                        var count = distinctPeople.Count(p => ParishRegistryInsights.NormalizeGender(p.Gender) == gender);
                        return (IReadOnlyList<string>)new[]
                        {
                            gender,
                            count.ToString(CultureInfo.InvariantCulture),
                            FormatShare(count, total),
                        };
                    })
                    .ToList();

                return new ParishReportResponse(
                    key,
                    "Gender distribution report",
                    "Registered people by gender, counted once per person.",
                    "Current records",
                    new[] { "Gender", "People", "Share" },
                    rows,
                    new[] { new ReportMetricDto("People with membership records", total.ToString(CultureInfo.InvariantCulture)) },
                    now);
            }

            case "age":
            {
                var distinctPeople = memberships.Select(m => m.PersonId).Distinct()
                    .Select(id => people.GetValueOrDefault(id))
                    .Where(p => p is not null)
                    .Select(p => p!)
                    .ToList();
                var total = distinctPeople.Count;
                var rows = Enum.GetValues<ParishAgeGroup>()
                    .Select(group =>
                    {
                        var count = distinctPeople.Count(p => ParishRegistryInsights.GetAgeGroup(p.DateOfBirth, today) == group);
                        return (IReadOnlyList<string>)new[]
                        {
                            ParishRegistryInsights.Label(group),
                            count.ToString(CultureInfo.InvariantCulture),
                            FormatShare(count, total),
                        };
                    })
                    .ToList();

                return new ParishReportResponse(
                    key,
                    "Age distribution report",
                    "Registered people by age group as of today, counted once per person.",
                    "Current records",
                    new[] { "Age group", "People", "Share" },
                    rows,
                    new[] { new ReportMetricDto("People with membership records", total.ToString(CultureInfo.InvariantCulture)) },
                    now);
            }

            case "households":
            {
                var households = await db.Households.AsNoTracking().OrderBy(h => h.HouseholdNumber).ToListAsync(ct);
                var householdMembers = await db.HouseholdMembers.AsNoTracking().ToListAsync(ct);
                var memberCounts = householdMembers.GroupBy(m => m.HouseholdId).ToDictionary(g => g.Key, g => g.Count());
                var headIds = households.Where(h => h.HeadOfHouseholdPersonId is not null)
                    .Select(h => h.HeadOfHouseholdPersonId!.Value).Distinct().ToList();
                var heads = await ParishWorkspaceSupport.LoadPeopleAsync(identityDb, headIds, ct);
                var rows = households
                    .Select(h =>
                    {
                        var headName = h.HeadOfHouseholdPersonId is { } headId
                            ? heads.GetValueOrDefault(headId)?.FullName ?? "Unknown"
                            : "Not assigned";
                        return (IReadOnlyList<string>)new[]
                        {
                            h.HouseholdNumber,
                            h.Name,
                            headName,
                            memberCounts.GetValueOrDefault(h.Id, 0).ToString(CultureInfo.InvariantCulture),
                            h.IsActive ? "Active" : "Inactive",
                        };
                    })
                    .ToList();

                return new ParishReportResponse(
                    key,
                    "Household report",
                    "Registered households with their head of household and current roster size.",
                    "Current records",
                    new[] { "Household #", "Name", "Head of household", "Members", "Status" },
                    rows,
                    new[]
                    {
                        new ReportMetricDto("Households", households.Count.ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Active households", households.Count(h => h.IsActive).ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Without a head", households.Count(h => h.HeadOfHouseholdPersonId is null).ToString(CultureInfo.InvariantCulture)),
                    },
                    now);
            }

            case "sacraments":
            {
                var entries = await db.SacramentEntries.AsNoTracking().ToListAsync(ct);
                var start = from ?? DateOnly.MinValue;
                var end = to ?? DateOnly.MaxValue;
                var inRange = entries.Where(e => e.EventDate >= start && e.EventDate <= end).ToList();
                var rows = Enum.GetValues<SacramentType>()
                    .Select(type =>
                    {
                        var count = inRange.Count(e => e.Type == type);
                        return (IReadOnlyList<string>)new[]
                        {
                            ParishWorkspaceSupport.SacramentLabel(type),
                            count.ToString(CultureInfo.InvariantCulture),
                        };
                    })
                    .ToList();

                return new ParishReportResponse(
                    key,
                    "Sacramental records report",
                    "Sacrament register entries by register type for the selected event-date range.",
                    from is null && to is null ? "All time" : $"{FormatDate(start)} to {FormatDate(end)}",
                    new[] { "Sacrament register", "Entries" },
                    rows,
                    new[]
                    {
                        new ReportMetricDto("Entries in period", inRange.Count.ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Corrections in period", inRange.Count(e => e.CorrectsEntryId is not null).ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("People with entries", inRange.Select(e => e.PersonId).Distinct().Count().ToString(CultureInfo.InvariantCulture)),
                    },
                    now);
            }

            case "unit-membership":
            {
                var activeMembershipIds = memberships.Where(m => m.Status == MembershipStatus.Active).Select(m => m.Id).ToHashSet();
                var openTerms = await db.MembershipUnitTerms.AsNoTracking().Where(t => t.EndDate == null).ToListAsync(ct);
                var activeTerms = openTerms.Where(t => activeMembershipIds.Contains(t.MembershipId)).ToList();
                var units = await organizationDb.OrganizationUnits.AsNoTracking().ToListAsync(ct);
                var unitById = units.ToDictionary(u => u.Id);
                var rows = activeTerms
                    .GroupBy(t => t.OrganizationUnitId)
                    .Select(group =>
                    {
                        var unit = unitById.GetValueOrDefault(group.Key);
                        return (IReadOnlyList<string>)new[]
                        {
                            unit?.Code ?? string.Empty,
                            unit?.Name ?? "Unknown unit",
                            group.Select(t => t.MembershipId).Distinct().Count().ToString(CultureInfo.InvariantCulture),
                        };
                    })
                    .OrderByDescending(row => int.Parse(row[2], CultureInfo.InvariantCulture))
                    .ThenBy(row => row[1], StringComparer.OrdinalIgnoreCase)
                    .ToList();

                return new ParishReportResponse(
                    key,
                    "Organizational membership report",
                    "Active members assigned to each organization unit through open unit terms.",
                    "Current records",
                    new[] { "Unit code", "Organization unit", "Assigned members" },
                    rows,
                    new[]
                    {
                        new ReportMetricDto("Active assignments", activeTerms.Count.ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Members with a unit", activeTerms.Select(t => t.MembershipId).Distinct().Count().ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Units with members", rows.Count.ToString(CultureInfo.InvariantCulture)),
                    },
                    now);
            }

            case "active-inactive":
            {
                var filtered = memberships
                    .Where(m => (from is null || m.JoinedDate >= from) && (to is null || m.JoinedDate <= to))
                    .OrderBy(m => people.GetValueOrDefault(m.PersonId)?.FullName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var rows = filtered
                    .Select(m =>
                    {
                        var person = people.GetValueOrDefault(m.PersonId);
                        return (IReadOnlyList<string>)new[]
                        {
                            m.MemberNumber,
                            person?.FullName ?? "Unknown person",
                            m.Status.ToString(),
                            FormatDate(m.JoinedDate),
                            m.EndedDate is { } ended ? FormatDate(ended) : "—",
                        };
                    })
                    .ToList();

                return new ParishReportResponse(
                    key,
                    "Active and inactive members report",
                    "Membership records with their current status, filtered by joined date.",
                    from is null && to is null ? "All time" : $"{FormatDate(from ?? DateOnly.MinValue)} to {FormatDate(to ?? DateOnly.MaxValue)}",
                    new[] { "Member #", "Full name", "Status", "Joined", "Ended" },
                    rows,
                    new[]
                    {
                        new ReportMetricDto("Active", filtered.Count(m => m.Status == MembershipStatus.Active).ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Inactive", filtered.Count(m => m.Status == MembershipStatus.Inactive).ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Transferred", filtered.Count(m => m.Status == MembershipStatus.Transferred).ToString(CultureInfo.InvariantCulture)),
                        new ReportMetricDto("Deceased", filtered.Count(m => m.Status == MembershipStatus.Deceased).ToString(CultureInfo.InvariantCulture)),
                    },
                    now);
            }

            default:
                return null;
        }
    }

    // ---------------------------------------------------------------- Query helpers

    private static bool TryParseStatus(string? raw, out MembershipStatus status)
    {
        status = default;
        if (string.IsNullOrWhiteSpace(raw) || string.Equals(raw.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var text = raw.Trim();
        return !int.TryParse(text, out _)
            && Enum.TryParse(text, ignoreCase: true, out status)
            && Enum.IsDefined(status);
    }

    private static bool TryParseGenderFilter(string? raw, out string gender)
    {
        gender = string.Empty;
        if (string.IsNullOrWhiteSpace(raw) || string.Equals(raw.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        gender = raw.Trim().ToLowerInvariant() switch
        {
            "male" or "m" => "Male",
            "female" or "f" => "Female",
            "unknown" or "unspecified" => "Unknown",
            _ => string.Empty,
        };
        return gender.Length > 0;
    }

    private static bool TryParseAgeGroup(string? raw, out ParishAgeGroup ageGroup)
    {
        ageGroup = default;
        if (string.IsNullOrWhiteSpace(raw) || string.Equals(raw.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return raw.Trim().ToLowerInvariant() switch
        {
            "child" or "children" => Found(ParishAgeGroup.Child, out ageGroup),
            "youth" => Found(ParishAgeGroup.Youth, out ageGroup),
            "adult" or "adults" => Found(ParishAgeGroup.Adult, out ageGroup),
            "senior" or "seniors" => Found(ParishAgeGroup.Senior, out ageGroup),
            "unknown" => Found(ParishAgeGroup.Unknown, out ageGroup),
            _ => false,
        };

        static bool Found(ParishAgeGroup value, out ParishAgeGroup target)
        {
            target = value;
            return true;
        }
    }

    private static bool MatchesSearch(ParishMembership membership, Person? person, string term)
    {
        static bool Has(string? value, string search) => value is not null && value.Contains(search, StringComparison.OrdinalIgnoreCase);
        return Has(membership.MemberNumber, term)
            || Has(person?.FullName, term)
            || Has(person?.FullNameAm, term)
            || Has(person?.NationalId, term)
            || Has(person?.Phone, term)
            || Has(person?.Email, term);
    }
}

/// <summary>Shared mapping helpers for the Parish Registry workspace endpoints.</summary>
internal static class ParishWorkspaceSupport
{
    public static async Task<Dictionary<Guid, Person>> LoadPeopleAsync(
        IdentityDbContext identityDb, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var idList = ids.Where(id => id != Guid.Empty).Distinct().ToList();
        if (idList.Count == 0)
        {
            return new Dictionary<Guid, Person>();
        }

        return await identityDb.People.AsNoTracking()
            .Where(p => idList.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);
    }

    public static string SacramentLabel(SacramentType type) => type switch
    {
        SacramentType.Baptism => "Infant Baptism (የልደት/ክርስትና)",
        SacramentType.Marriage => "Marriage (የጋብቻ)",
        SacramentType.Funeral => "Death & Burial (የሙታን)",
        SacramentType.AdultConvertBaptism => "Convert Baptism (የአዳዲስ ተጠማቂያን)",
        SacramentType.CatechumenEntry => "Catechumen Entry",
        _ => type.ToString(),
    };

    public static MemberDirectoryItem ToDirectoryItem(
        ParishMembership membership,
        Person? person,
        Household? household,
        bool hasOpenUnitTerm,
        IEthiopianCalendar calendar,
        DateOnly today)
    {
        var age = ParishRegistryInsights.GetAgeYears(person?.DateOfBirth, today);
        return new MemberDirectoryItem(
            membership.Id,
            membership.PersonId,
            membership.MemberNumber,
            person?.FullName ?? "Unknown person",
            person?.FullNameAm,
            person?.Gender,
            person?.DateOfBirth,
            person?.Phone,
            person?.Email,
            membership.Status,
            membership.JoinedDate,
            ParishRegistryHelpers.ToDualDate(membership.JoinedDate, calendar),
            membership.EndedDate,
            membership.EndedDate is { } ended ? ParishRegistryHelpers.ToDualDate(ended, calendar) : null,
            membership.HouseholdId,
            household?.HouseholdNumber,
            household?.Name,
            age,
            ParishRegistryInsights.Label(ParishRegistryInsights.GetAgeGroup(person?.DateOfBirth, today)),
            hasOpenUnitTerm,
            membership.Notes);
    }

    public static MemberProfileDto ToProfileDto(ParishMemberProfile profile) => new(
        profile.Id,
        profile.PersonId,
        profile.ChristianName,
        profile.MaritalStatus,
        profile.ConfessorPersonId,
        profile.ConfessorName,
        profile.EducationLevel,
        profile.FieldOfStudy,
        profile.Occupation,
        profile.City,
        profile.SubCity,
        profile.Kebele,
        profile.SecondaryPhone,
        profile.LegacyFamilySize,
        profile.ModifiedAtUtc);

    public static async Task<Dictionary<Guid, SacramentEntryResponse>> LoadSacramentResponsesAsync(
        ParishRegistryDbContext db,
        IEthiopianCalendar calendar,
        IReadOnlyCollection<SacramentRegisterEntry> entries,
        CancellationToken ct)
    {
        var ids = entries.Select(e => e.Id).ToList();
        var baptisms = ids.Count == 0
            ? new Dictionary<Guid, BaptismRegisterDetail>()
            : await db.BaptismDetails.AsNoTracking().Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);
        var converts = ids.Count == 0
            ? new Dictionary<Guid, ConvertBaptismRegisterDetail>()
            : await db.ConvertBaptismDetails.AsNoTracking().Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);
        var marriages = ids.Count == 0
            ? new Dictionary<Guid, MarriageRegisterDetail>()
            : await db.MarriageDetails.AsNoTracking().Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);
        var deaths = ids.Count == 0
            ? new Dictionary<Guid, DeathBurialRegisterDetail>()
            : await db.DeathBurialDetails.AsNoTracking().Where(d => ids.Contains(d.SacramentEntryId)).ToDictionaryAsync(d => d.SacramentEntryId, ct);

        return entries.ToDictionary(e => e.Id, e => new SacramentEntryResponse(
            e.Id, e.EntryNumber, e.Type, e.PersonId, e.RelatedPersonId, e.HouseholdId,
            e.EventDate, ParishRegistryHelpers.ToDualDate(e.EventDate, calendar),
            e.Location, e.Officiant, e.ChristianName, e.ConfessorPersonId, e.ConfessorName,
            e.ContactPhone, e.LegacySerialNumber, e.CorrectsEntryId, e.CorrectionReason, e.Notes,
            e.CreatedAtUtc,
            baptisms.GetValueOrDefault(e.Id),
            converts.GetValueOrDefault(e.Id),
            marriages.GetValueOrDefault(e.Id),
            deaths.GetValueOrDefault(e.Id)));
    }

    public static string BuildActivitySummary(string entityName, string action, string? newValues)
    {
        var entity = entityName switch
        {
            "ParishMembership" => "Membership",
            "ParishMemberProfile" => "Member profile",
            "HouseholdMember" => "Household member",
            "MembershipUnitTerm" => "Organization assignment",
            "SacramentRegisterEntry" => "Sacrament record",
            "Person" => "Person record",
            _ => entityName,
        };

        return action switch
        {
            "Created" => entityName == "ParishMembership" ? "Membership registered" : $"{entity} created",
            "Updated" => $"{entity} updated",
            "Removed" or "Deleted" => $"{entity} removed",
            "StatusChanged" => DescribeStatusChange(newValues) ?? "Membership status changed",
            "ConfessorAssigned" => "Confessor assigned",
            "ConfessorChanged" => "Confessor changed",
            "ConfessorCleared" => "Confessor removed",
            _ => $"{entity} {action}",
        };
    }

    private static string? DescribeStatusChange(string? newValues)
    {
        if (string.IsNullOrWhiteSpace(newValues))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(newValues);
            var root = document.RootElement;
            var status = root.TryGetProperty("status", out var statusElement) ? statusElement.GetString() : null;
            var reason = root.TryGetProperty("reason", out var reasonElement) ? reasonElement.GetString() : null;
            if (string.IsNullOrWhiteSpace(status))
            {
                return null;
            }

            return string.IsNullOrWhiteSpace(reason)
                ? $"Membership status changed to {status}"
                : $"Membership status changed to {status}: {reason}";
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
