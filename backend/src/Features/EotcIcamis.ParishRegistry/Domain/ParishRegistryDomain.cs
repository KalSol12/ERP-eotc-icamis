using EotcIcamis.Core.Primitives;

namespace EotcIcamis.ParishRegistry.Domain;

public enum MembershipStatus
{
    Active = 0,
    Inactive = 1,
    Transferred = 2,
    Deceased = 3,
}

public enum HouseholdRelationship
{
    Head = 0,
    Spouse = 1,
    Child = 2,
    Parent = 3,
    Other = 4,
}

public enum SacramentType
{
    Baptism = 0,
    Marriage = 1,
    Funeral = 2,
}

/// <summary>A household record. Household members point to the shared Identity Person records.</summary>
public sealed class Household : TenantEntity
{
    public string HouseholdNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? HeadOfHouseholdPersonId { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>Church membership history for a person. PersonId references Identity without a cross-module FK.</summary>
public sealed class ParishMembership : TenantEntity
{
    public Guid PersonId { get; set; }
    public Guid? HouseholdId { get; set; }
    public string MemberNumber { get; set; } = string.Empty;
    public MembershipStatus Status { get; set; } = MembershipStatus.Active;
    public DateOnly JoinedDate { get; set; }
    public DateOnly? EndedDate { get; set; }
    public string? Notes { get; set; }
}

/// <summary>A recorded change to a membership's status.</summary>
public sealed class MembershipStatusEntry : TenantEntity
{
    public Guid MembershipId { get; set; }
    public MembershipStatus Status { get; set; }
    public DateOnly EffectiveDate { get; set; }
}

/// <summary>A person's relationship to a household, using the Identity person identifier.</summary>
public sealed class HouseholdMember : TenantEntity
{
    public Guid HouseholdId { get; set; }
    public Guid PersonId { get; set; }
    public HouseholdRelationship Relationship { get; set; }
}

/// <summary>A membership's association with an existing organization unit.</summary>
public sealed class MembershipUnitTerm : TenantEntity
{
    public Guid MembershipId { get; set; }
    public Guid OrganizationUnitId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}

/// <summary>
/// Historical sacrament register entry. Corrections are new linked entries so the original is retained.
/// Dates are stored as Gregorian DateOnly values. Ethiopian calendar input/rendering belongs at the API boundary.
/// </summary>
public sealed class SacramentRegisterEntry : TenantEntity
{
    public string EntryNumber { get; set; } = string.Empty;
    public SacramentType Type { get; set; }
    public Guid PersonId { get; set; }
    public Guid? RelatedPersonId { get; set; }
    public Guid? HouseholdId { get; set; }
    public DateOnly EventDate { get; set; }
    public string? Location { get; set; }
    public string? Officiant { get; set; }
    public Guid? CorrectsEntryId { get; set; }
    public string? CorrectionReason { get; set; }
    public string? Notes { get; set; }
}
