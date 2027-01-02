using EotcIcamis.ParishRegistry.Domain;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>Request and response shapes for the Parish Registry workspace (dashboard, members, confessors, reports).</summary>
public sealed record CountItem(string Label, int Count);

public sealed record PendingTaskDto(string Key, string Title, string Description, int Count, string TargetSection);

public sealed record RecentRegistrationDto(
    Guid MembershipId,
    Guid PersonId,
    string MemberNumber,
    string FullName,
    string? FullNameAm,
    MembershipStatus Status,
    DateOnly JoinedDate,
    DateTimeOffset RecordedAtUtc);

public sealed record RecentStatusChangeDto(
    Guid MembershipId,
    Guid PersonId,
    string MemberNumber,
    string FullName,
    MembershipStatus Status,
    DateOnly EffectiveDate,
    string? Reason,
    DateTimeOffset RecordedAtUtc);

public sealed record ParishDashboardResponse(
    int TotalMembers,
    int ActiveMembers,
    int InactiveMembers,
    int TransferredMembers,
    int DeceasedMembers,
    int NewRegistrationsLast30Days,
    int MaleMembers,
    int FemaleMembers,
    int UnknownGenderMembers,
    IReadOnlyList<CountItem> AgeGroups,
    int TotalHouseholds,
    int ActiveHouseholds,
    int MembersWithoutHousehold,
    int SacramentEntries,
    IReadOnlyList<CountItem> SacramentsByType,
    IReadOnlyList<CountItem> StatusDistribution,
    IReadOnlyList<RecentRegistrationDto> RecentRegistrations,
    IReadOnlyList<RecentStatusChangeDto> RecentStatusChanges,
    IReadOnlyList<PendingTaskDto> PendingTasks);

public sealed record MemberDirectoryItem(
    Guid MembershipId,
    Guid PersonId,
    string MemberNumber,
    string FullName,
    string? FullNameAm,
    string? Gender,
    DateOnly? DateOfBirth,
    string? Phone,
    string? Email,
    MembershipStatus Status,
    DateOnly JoinedDate,
    DualDateDto JoinedDateDual,
    DateOnly? EndedDate,
    DualDateDto? EndedDateDual,
    Guid? HouseholdId,
    string? HouseholdNumber,
    string? HouseholdName,
    int? AgeYears,
    string AgeGroup,
    bool HasOpenUnitTerm,
    string? Notes);

public sealed record MemberDirectoryPage(int Total, int Page, int PageSize, IReadOnlyList<MemberDirectoryItem> Items);

public sealed record PersonDetailDto(
    Guid Id,
    string Code,
    string FullName,
    string? FullNameAm,
    string? Gender,
    DateOnly? DateOfBirth,
    string? Phone,
    string? Email,
    string? NationalId,
    bool IsActive,
    int? AgeYears,
    string AgeGroup);

public sealed record MemberProfileDto(
    Guid Id,
    Guid PersonId,
    string? ChristianName,
    MaritalStatus MaritalStatus,
    Guid? ConfessorPersonId,
    string? ConfessorName,
    string? EducationLevel,
    string? FieldOfStudy,
    string? Occupation,
    string? City,
    string? SubCity,
    string? Kebele,
    string? SecondaryPhone,
    int? LegacyFamilySize,
    DateTimeOffset? ModifiedAtUtc);

public sealed record HouseholdDetailDto(
    Guid Id,
    string HouseholdNumber,
    string Name,
    Guid? HeadOfHouseholdPersonId,
    string? HeadName,
    string? Address,
    string? City,
    string? SubCity,
    string? Kebele,
    string? Phone,
    bool IsActive);

public sealed record HouseholdMemberSummaryDto(
    Guid Id,
    Guid PersonId,
    string FullName,
    string? FullNameAm,
    string? Phone,
    HouseholdRelationship Relationship,
    bool IsHead,
    string? MemberNumber,
    MembershipStatus? MembershipStatus);

public sealed record ConfessorSummaryDto(Guid? PersonId, string? Name, string? Phone);

public sealed record MemberStatusHistoryDto(
    Guid Id,
    MembershipStatus Status,
    DateOnly EffectiveDate,
    DualDateDto EffectiveDateDual,
    string? Reason,
    DateTimeOffset RecordedAtUtc);

public sealed record MemberUnitAssignmentDto(
    Guid Id,
    Guid OrganizationUnitId,
    string UnitCode,
    string UnitName,
    string? UnitNameAm,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool IsActive);

public sealed record MemberRecordDto(
    Guid MembershipId,
    string MemberNumber,
    MembershipStatus Status,
    DateOnly JoinedDate,
    DateOnly? EndedDate);

public sealed record MemberActivityDto(
    Guid Id,
    string Action,
    string EntityName,
    string? ActorUserName,
    string? Summary,
    DateTimeOffset OccurredAtUtc);

public sealed record ConfessorHistoryItemDto(
    Guid Id,
    string Action,
    string? FromConfessorName,
    Guid? FromConfessorPersonId,
    string? ToConfessorName,
    Guid? ToConfessorPersonId,
    string? ActorUserName,
    DateTimeOffset OccurredAtUtc);

public sealed record MemberOverviewResponse(
    MemberDirectoryItem Member,
    PersonDetailDto? Person,
    MemberProfileDto? Profile,
    HouseholdDetailDto? Household,
    IReadOnlyList<HouseholdMemberSummaryDto> HouseholdMembers,
    ConfessorSummaryDto? Confessor,
    IReadOnlyList<SacramentEntryResponse> Sacraments,
    IReadOnlyList<MemberStatusHistoryDto> MembershipHistory,
    IReadOnlyList<MemberUnitAssignmentDto> UnitAssignments,
    IReadOnlyList<MemberRecordDto> OtherMemberships,
    IReadOnlyList<MemberActivityDto> Activity,
    IReadOnlyList<ConfessorHistoryItemDto> ConfessorHistory);

public sealed record RegisterMemberRequest(
    Guid? PersonId,
    string FullName,
    string? FullNameAm,
    string? Gender,
    DateOnly? DateOfBirth,
    string? Phone,
    string? Email,
    string? ChristianName,
    MaritalStatus MaritalStatus,
    Guid? HouseholdId,
    string? MemberNumber,
    DateOnly JoinedDate,
    MembershipStatus Status,
    DateOnly? EndedDate,
    string? Notes,
    Guid? ConfessorPersonId,
    string? EducationLevel,
    string? FieldOfStudy,
    string? Occupation,
    string? City,
    string? SubCity,
    string? Kebele,
    string? SecondaryPhone,
    DateOnly? BaptismDate = null,
    string? BaptismLocation = null,
    string? BaptismOfficiant = null,
    string? NationalId = null);

public sealed record RegisterMemberResult(Guid MembershipId, Guid PersonId, string MemberNumber, string FullName);

public sealed record UpdateMemberPersonRequest(
    string FullName,
    string? FullNameAm,
    string? Gender,
    DateOnly? DateOfBirth,
    string? Phone,
    string? Email,
    string? NationalId = null);

public sealed record AssignConfessorRequest(Guid? ConfessorPersonId, string? ConfessorName);

public sealed record ConfessorOptionDto(Guid? PersonId, string Name, string? Phone, int AssignedMemberCount);

public sealed record ConfessorAssignmentDto(
    Guid MembershipId,
    Guid MemberPersonId,
    string MemberName,
    string MemberNumber,
    MembershipStatus Status,
    Guid? ConfessorPersonId,
    string? ConfessorName,
    DateTimeOffset? AssignedAtUtc);

public sealed record UnassignedMemberDto(Guid MembershipId, Guid PersonId, string MemberNumber, string MemberName, DateOnly JoinedDate);

public sealed record ConfessorDirectoryResponse(
    IReadOnlyList<ConfessorOptionDto> Confessors,
    IReadOnlyList<ConfessorAssignmentDto> Assignments,
    IReadOnlyList<UnassignedMemberDto> UnassignedMembers);

public sealed record HouseholdDetailResponse(HouseholdDetailDto Household, IReadOnlyList<HouseholdMemberSummaryDto> Members);

public sealed record UpdateHouseholdMemberRequest(HouseholdRelationship Relationship);

public sealed record SacramentEntryDetailResponse(
    SacramentEntryResponse Entry,
    SacramentEntryResponse? OriginalEntry,
    IReadOnlyList<SacramentEntryResponse> Corrections);

public sealed record ReportMetricDto(string Label, string Value);

public sealed record ParishReportResponse(
    string Report,
    string Title,
    string Description,
    string PeriodLabel,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    IReadOnlyList<ReportMetricDto> Metrics,
    DateTimeOffset GeneratedAtUtc);
