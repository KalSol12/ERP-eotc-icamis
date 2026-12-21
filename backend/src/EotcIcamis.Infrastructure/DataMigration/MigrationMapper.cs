using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Infrastructure.DataMigration;

/// <summary>
/// Maps legacy database records to new schema entities.
/// Each mapping strategy handles data transformation and validation.
/// </summary>
public sealed class MigrationMapper
{
    /// <summary>
    /// Record of a legacy ID mapped to a new ID.
    /// </summary>
    public sealed record IdMapping(string EntityType, string LegacyId, Guid NewId);

    /// <summary>
    /// Migration statistics for tracking progress.
    /// </summary>
    public sealed record MigrationStats(
        int TotalRecords,
        int MigratedRecords,
        int SkippedRecords,
        int FailedRecords,
        List<string> Errors);

    /// <summary>
    /// Maps a legacy organization unit to a new OrganizationUnit.
    /// </summary>
    public static Organization.Domain.OrganizationUnit? MapOrganizationUnit(
        Guid churchId,
        dynamic legacyUnit,
        Dictionary<string, Guid> typeMappings)
    {
        try
        {
            var legacyTypeCode = legacyUnit.TypeCode as string;
            if (!typeMappings.TryGetValue(legacyTypeCode ?? "", out var typeId))
            {
                return null; // Skip if type not mapped
            }

            return new Organization.Domain.OrganizationUnit
            {
                ChurchId = churchId,
                OrganizationTypeId = typeId,
                ParentId = legacyUnit.ParentId is Guid parentId ? parentId : null,
                Code = legacyUnit.Code as string ?? string.Empty,
                Name = legacyUnit.Name as string ?? string.Empty,
                NameAm = legacyUnit.NameAm as string,
                SortOrder = legacyUnit.SortOrder ?? 0,
                IsActive = true,
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Maps a legacy person to a new Person.
    /// </summary>
    public static Identity.Domain.Person? MapPerson(
        Guid churchId,
        dynamic legacyPerson)
    {
        try
        {
            return new Identity.Domain.Person
            {
                ChurchId = churchId,
                Code = legacyPerson.Code as string ?? string.Empty,
                FirstName = legacyPerson.FirstName as string ?? string.Empty,
                FatherName = legacyPerson.FatherName as string,
                GrandfatherName = legacyPerson.GrandfatherName as string,
                FullName = legacyPerson.FullName as string ?? string.Empty,
                FullNameAm = legacyPerson.FullNameAm as string,
                Phone = legacyPerson.Phone as string,
                Email = legacyPerson.Email as string,
                DateOfBirth = legacyPerson.DateOfBirth is DateTime dob ? DateOnly.FromDateTime(dob) : null,
                Gender = legacyPerson.Gender as string,
                IsActive = true,
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Maps a legacy user to a new User.
    /// </summary>
    public static Identity.Domain.User? MapUser(
        dynamic legacyUser,
        string passwordHash)
    {
        try
        {
            return new Identity.Domain.User
            {
                UserName = legacyUser.UserName as string ?? string.Empty,
                NormalizedUserName = (legacyUser.UserName as string ?? string.Empty).ToUpperInvariant(),
                PasswordHash = passwordHash,
                DisplayName = legacyUser.DisplayName as string ?? string.Empty,
                IsActive = true,
                FailedAccessCount = 0,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                CreatedAtUtc = DateTimeOffset.UtcNow,
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Maps a legacy policy to a new Policy.
    /// </summary>
    public static Governance.Domain.Policy? MapPolicy(
        Guid churchId,
        dynamic legacyPolicy)
    {
        try
        {
            return new Governance.Domain.Policy
            {
                ChurchId = churchId,
                Code = legacyPolicy.Code as string ?? string.Empty,
                Title = legacyPolicy.Title as string ?? string.Empty,
                TitleAm = legacyPolicy.TitleAm as string,
                Description = legacyPolicy.Description as string,
                Version = legacyPolicy.Version ?? 1,
                EffectiveDate = legacyPolicy.EffectiveDate is DateTime ed ? DateOnly.FromDateTime(ed) : null,
                ExpiryDate = legacyPolicy.ExpiryDate is DateTime exd ? DateOnly.FromDateTime(exd) : null,
                Status = MapPolicyStatus(legacyPolicy.Status as string),
                Notes = legacyPolicy.Notes as string,
                IsActive = true,
            };
        }
        catch
        {
            return null;
        }
    }

    private static Governance.Domain.PolicyStatus MapPolicyStatus(string? status)
    {
        return status?.ToLowerInvariant() switch
        {
            "draft" => Governance.Domain.PolicyStatus.Draft,
            "pending" => Governance.Domain.PolicyStatus.PendingApproval,
            "approved" => Governance.Domain.PolicyStatus.Approved,
            "superseded" => Governance.Domain.PolicyStatus.Superseded,
            "archived" => Governance.Domain.PolicyStatus.Archived,
            _ => Governance.Domain.PolicyStatus.Draft,
        };
    }

    /// <summary>
    /// Maps a legacy employee to a new Employee.
    /// </summary>
    public static Workforce.Domain.Employee? MapEmployee(
        Guid churchId,
        dynamic legacyEmployee,
        Guid personId)
    {
        try
        {
            return new Workforce.Domain.Employee
            {
                ChurchId = churchId,
                PersonId = personId,
                EmployeeNumber = legacyEmployee.EmployeeNumber as string ?? string.Empty,
                OrganizationUnitId = legacyEmployee.OrganizationUnitId is Guid ouid ? ouid : null,
                PositionId = legacyEmployee.PositionId is Guid pid ? pid : null,
                Status = MapEmploymentStatus(legacyEmployee.Status as string),
                HireDate = legacyEmployee.HireDate is DateTime hd ? DateOnly.FromDateTime(hd) : DateOnly.MinValue,
                TerminationDate = legacyEmployee.TerminationDate is DateTime td ? DateOnly.FromDateTime(td) : null,
                TerminationReason = legacyEmployee.TerminationReason as string,
                WorkLocation = legacyEmployee.WorkLocation as string,
                Department = legacyEmployee.Department as string,
                JobTitle = legacyEmployee.JobTitle as string,
                JobTitleAm = legacyEmployee.JobTitleAm as string,
                WorkEmail = legacyEmployee.WorkEmail as string,
                WorkPhone = legacyEmployee.WorkPhone as string,
                EmergencyContactName = legacyEmployee.EmergencyContactName as string,
                EmergencyContactPhone = legacyEmployee.EmergencyContactPhone as string,
                EmergencyContactRelationship = legacyEmployee.EmergencyContactRelationship as string,
                Notes = legacyEmployee.Notes as string,
                IsActive = true,
            };
        }
        catch
        {
            return null;
        }
    }

    private static Workforce.Domain.EmploymentStatus MapEmploymentStatus(string? status)
    {
        return status?.ToLowerInvariant() switch
        {
            "active" => Workforce.Domain.EmploymentStatus.Active,
            "onleave" => Workforce.Domain.EmploymentStatus.OnLeave,
            "suspended" => Workforce.Domain.EmploymentStatus.Suspended,
            "terminated" => Workforce.Domain.EmploymentStatus.Terminated,
            "resigned" => Workforce.Domain.EmploymentStatus.Resigned,
            "retired" => Workforce.Domain.EmploymentStatus.Retired,
            _ => Workforce.Domain.EmploymentStatus.Active,
        };
    }
}
