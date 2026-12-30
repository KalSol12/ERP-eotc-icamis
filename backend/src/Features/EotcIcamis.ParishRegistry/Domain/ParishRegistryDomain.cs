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
    AdultConvertBaptism = 3,
    CatechumenEntry = 4,
}

public enum MaritalStatus
{
    Unknown = 0,
    Single = 1,
    Married = 2,
    Widowed = 3,
    Divorced = 4,
    Monastic = 5,
}

/// <summary>A household record. Household members point to the shared Identity Person records.</summary>
public sealed class Household : TenantEntity
{
    public string HouseholdNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? HeadOfHouseholdPersonId { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? Kebele { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Parish-specific profile for a shared Identity <c>Person</c> (covers Ye Miemenan Mezigeb).
/// Keeps Identity.Person minimal; PersonId references Identity without a cross-module FK.
/// </summary>
public sealed class ParishMemberProfile : TenantEntity
{
    public Guid PersonId { get; set; }
    public string? ChristianName { get; set; }
    public MaritalStatus MaritalStatus { get; set; } = MaritalStatus.Unknown;
    public Guid? ConfessorPersonId { get; set; }
    public string? ConfessorName { get; set; }
    public string? EducationLevel { get; set; }
    public string? FieldOfStudy { get; set; }
    public string? Occupation { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? Kebele { get; set; }
    public string? SecondaryPhone { get; set; }
    /// <summary>Snapshot of legacy Excel family size only; live count is derived from HouseholdMember rows.</summary>
    public int? LegacyFamilySize { get; set; }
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

/// <summary>A recorded change to a membership's status, kept as append-only history.</summary>
public sealed class MembershipStatusEntry : TenantEntity
{
    public Guid MembershipId { get; set; }
    public MembershipStatus Status { get; set; }
    public DateOnly EffectiveDate { get; set; }
    /// <summary>Why the status changed (for example transfer or bereavement). Null for legacy entries.</summary>
    public string? Reason { get; set; }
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
    public string? ChristianName { get; set; }
    public Guid? ConfessorPersonId { get; set; }
    public string? ConfessorName { get; set; }
    public string? ContactPhone { get; set; }
    public string? LegacySerialNumber { get; set; }
    public Guid? CorrectsEntryId { get; set; }
    public string? CorrectionReason { get; set; }
    public string? Notes { get; set; }
}

/// <summary>Typed detail for infant birth &amp; baptism register entries (Ye Lidet Mezige).</summary>
public sealed class BaptismRegisterDetail : TenantEntity
{
    public Guid SacramentEntryId { get; set; }
    public DateOnly? BirthDate { get; set; }
    public Guid? MotherPersonId { get; set; }
    public string? MotherName { get; set; }
    public string? BirthCertificateNumber { get; set; }
}

/// <summary>Typed detail for adult convert baptism register entries (Ye Adis Tetemaki Mezigeb).</summary>
public sealed class ConvertBaptismRegisterDetail : TenantEntity
{
    public Guid SacramentEntryId { get; set; }
    public int? AgeAtBaptism { get; set; }
    public string? PreviousDenomination { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? Kebele { get; set; }
}

/// <summary>Typed detail for marriage register entries (Ye Gabich Mezigeb).</summary>
public sealed class MarriageRegisterDetail : TenantEntity
{
    public Guid SacramentEntryId { get; set; }
    public string? GroomChristianName { get; set; }
    public string? BrideChristianName { get; set; }
    public string? MarriageCertificateNumber { get; set; }
}

/// <summary>
/// Typed detail for death &amp; burial register entries (Ye Mutan Mezigeb).
/// Keeps DeathDate and BurialDate separate even though legacy Excel combines them.
/// </summary>
public sealed class DeathBurialRegisterDetail : TenantEntity
{
    public Guid SacramentEntryId { get; set; }
    public int? AgeAtDeath { get; set; }
    public DateOnly? DeathDate { get; set; }
    public DateOnly? BurialDate { get; set; }
    public string? CauseOfDeath { get; set; }
    public string? NextOfKinName { get; set; }
    public string? NextOfKinRelationship { get; set; }
    public string? NextOfKinPhone { get; set; }
}
