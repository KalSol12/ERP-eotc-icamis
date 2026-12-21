using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Workforce.Domain;

/// <summary>
/// Employment status of an employee (Blueprint section 7).
/// </summary>
public enum EmploymentStatus
{
    Active = 0,
    OnLeave = 1,
    Suspended = 2,
    Terminated = 3,
    Resigned = 4,
    Retired = 5,
}

/// <summary>
/// Employment contract type (Blueprint section 7).
/// </summary>
public enum ContractType
{
    Permanent = 0,
    FixedTerm = 1,
    Contract = 2,
    Probation = 3,
    Internship = 4,
}

/// <summary>
/// Leave type (Blueprint section 7).
/// </summary>
public enum LeaveType
{
    Annual = 0,
    Sick = 1,
    Maternity = 2,
    Paternity = 3,
    Compassionate = 4,
    Study = 5,
    Unpaid = 6,
    Other = 7,
}

/// <summary>
/// Leave request status (Blueprint section 7).
/// </summary>
public enum LeaveStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3,
}

/// <summary>
/// Performance rating (Blueprint section 7).
/// </summary>
public enum PerformanceRating
{
    Outstanding = 0,
    ExceedsExpectations = 1,
    MeetsExpectations = 2,
    NeedsImprovement = 3,
    Unsatisfactory = 4,
}

/// <summary>
/// Recruitment status (Blueprint section 7).
/// </summary>
public enum RecruitmentStatus
{
    Applied = 0,
    Screening = 1,
    InterviewScheduled = 2,
    InterviewCompleted = 3,
    OfferExtended = 4,
    OfferAccepted = 5,
    OfferDeclined = 6,
    Hired = 7,
    Rejected = 8,
}

/// <summary>
/// Disciplinary action severity (Blueprint section 7).
/// </summary>
public enum DisciplinarySeverity
{
    VerbalWarning = 0,
    WrittenWarning = 1,
    FinalWarning = 2,
    Suspension = 3,
    Demotion = 4,
    Termination = 5,
}

/// <summary>
/// Employee profile extending the Person concept with employment-specific details (Blueprint section 7).
/// Linked to Person via PersonId from the Identity module.
/// </summary>
public class Employee : TenantEntity
{
    public string EmployeeNumber { get; set; } = string.Empty;

    /// <summary>Reference to the Person record in the Identity module.</summary>
    public Guid PersonId { get; set; }

    public Guid? OrganizationUnitId { get; set; }

    public Guid? PositionId { get; set; }

    public EmploymentStatus Status { get; set; } = EmploymentStatus.Active;

    /// <summary>Date when the employee was hired.</summary>
    public DateOnly HireDate { get; set; }

    /// <summary>Date when employment ended, if applicable.</summary>
    public DateOnly? TerminationDate { get; set; }

    /// <summary>Reason for termination.</summary>
    public string? TerminationReason { get; set; }

    /// <summary>Primary work location.</summary>
    public string? WorkLocation { get; set; }

    /// <summary>Employee department or division.</summary>
    public string? Department { get; set; }

    /// <summary>Employee job title.</summary>
    public string? JobTitle { get; set; }

    /// <summary>Employee job title in Amharic.</summary>
    public string? JobTitleAm { get; set; }

    /// <summary>Work email address.</summary>
    public string? WorkEmail { get; set; }

    /// <summary>Work phone number.</summary>
    public string? WorkPhone { get; set; }

    /// <summary>Emergency contact name.</summary>
    public string? EmergencyContactName { get; set; }

    /// <summary>Emergency contact phone.</summary>
    public string? EmergencyContactPhone { get; set; }

    /// <summary>Emergency contact relationship.</summary>
    public string? EmergencyContactRelationship { get; set; }

    /// <summary>Additional notes about the employee.</summary>
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Employment contract details with start/end dates, salary, and terms (Blueprint section 7).
/// </summary>
public class EmploymentContract : TenantEntity
{
    public string ContractNumber { get; set; } = string.Empty;

    public Guid EmployeeId { get; set; }

    public ContractType Type { get; set; } = ContractType.Permanent;

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    /// <summary>Base salary amount.</summary>
    public decimal Salary { get; set; }

    /// <summary>Salary currency (e.g., ETB, USD).</summary>
    public string Currency { get; set; } = "ETB";

    /// <summary>Salary frequency (e.g., Monthly, Biweekly).</summary>
    public string SalaryFrequency { get; set; } = "Monthly";

    /// <summary>Standard working hours per week.</summary>
    public decimal HoursPerWeek { get; set; } = 40m;

    /// <summary>Contract terms and conditions.</summary>
    public string? Terms { get; set; }

    /// <summary>Whether the contract is currently active.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Leave request with type, dates, and approval workflow (Blueprint section 7).
/// </summary>
public class LeaveRequest : TenantEntity
{
    public string RequestNumber { get; set; } = string.Empty;

    public Guid EmployeeId { get; set; }

    public LeaveType Type { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    /// <summary>Total number of leave days requested.</summary>
    public decimal DaysRequested { get; set; }

    /// <summary>Reason for leave request.</summary>
    public string? Reason { get; set; }

    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;

    /// <summary>User who approved the request.</summary>
    public Guid? ApprovedByUserId { get; set; }

    /// <summary>When the request was approved.</summary>
    public DateTimeOffset? ApprovedAtUtc { get; set; }

    /// <summary>Approval or rejection comments.</summary>
    public string? ApprovalComments { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Leave accrual and balance tracking per employee (Blueprint section 7).
/// </summary>
public class LeaveBalance : TenantEntity
{
    public Guid EmployeeId { get; set; }

    public LeaveType Type { get; set; }

    /// <summary>Fiscal year this balance applies to.</summary>
    public string FiscalYear { get; set; } = string.Empty;

    /// <summary>Total leave days accrued.</summary>
    public decimal AccruedDays { get; set; }

    /// <summary>Total leave days taken.</summary>
    public decimal TakenDays { get; set; }

    /// <summary>Remaining leave balance.</summary>
    public decimal RemainingDays { get; set; }

    /// <summary>Leave days carried forward from previous year.</summary>
    public decimal CarriedForwardDays { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Daily attendance with check-in/out and hours worked (Blueprint section 7).
/// </summary>
public class AttendanceRecord : TenantEntity
{
    public Guid EmployeeId { get; set; }

    public DateOnly AttendanceDate { get; set; }

    /// <summary>Check-in time.</summary>
    public TimeOnly? CheckInTime { get; set; }

    /// <summary>Check-out time.</summary>
    public TimeOnly? CheckOutTime { get; set; }

    /// <summary>Total hours worked.</summary>
    public decimal HoursWorked { get; set; }

    /// <summary>Whether the employee was on leave.</summary>
    public bool IsOnLeave { get; set; }

    /// <summary>Whether the attendance was approved.</summary>
    public bool IsApproved { get; set; }

    /// <summary>Notes about the attendance record.</summary>
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Performance review with ratings and feedback (Blueprint section 7).
/// </summary>
public class PerformanceReview : TenantEntity
{
    public string ReviewNumber { get; set; } = string.Empty;

    public Guid EmployeeId { get; set; }

    /// <summary>Review period start date.</summary>
    public DateOnly PeriodStartDate { get; set; }

    /// <summary>Review period end date.</summary>
    public DateOnly PeriodEndDate { get; set; }

    /// <summary>Review date.</summary>
    public DateOnly ReviewDate { get; set; }

    /// <summary>Reviewer Person ID.</summary>
    public Guid? ReviewerPersonId { get; set; }

    public PerformanceRating OverallRating { get; set; }

    /// <summary>Review comments and feedback.</summary>
    public string? Comments { get; set; }

    /// <summary>Goals for the next review period.</summary>
    public string? Goals { get; set; }

    /// <summary>Employee's response to the review.</summary>
    public string? EmployeeResponse { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Recruitment records for candidates, interviews, and hiring (Blueprint section 7).
/// </summary>
public class Recruitment : TenantEntity
{
    public string RecruitmentNumber { get; set; } = string.Empty;

    /// <summary>Position being recruited for.</summary>
    public Guid? PositionId { get; set; }

    /// <summary>Organization unit hiring.</summary>
    public Guid? OrganizationUnitId { get; set; }

    /// <summary>Candidate's full name.</summary>
    public string CandidateName { get; set; } = string.Empty;

    /// <summary>Candidate's email address.</summary>
    public string? CandidateEmail { get; set; }

    /// <summary>Candidate's phone number.</summary>
    public string? CandidatePhone { get; set; }

    /// <summary>Job title applied for.</summary>
    public string? AppliedPosition { get; set; }

    public RecruitmentStatus Status { get; set; } = RecruitmentStatus.Applied;

    /// <summary>Application date.</summary>
    public DateOnly ApplicationDate { get; set; }

    /// <summary>Scheduled interview date.</summary>
    public DateOnly? InterviewDate { get; set; }

    /// <summary>Interview notes.</summary>
    public string? InterviewNotes { get; set; }

    /// <summary>Reference to the hired Employee record, if applicable.</summary>
    public Guid? HiredEmployeeId { get; set; }

    /// <summary>Rejection reason, if applicable.</summary>
    public string? RejectionReason { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Training completed by employees (Blueprint section 7).
/// </summary>
public class TrainingRecord : TenantEntity
{
    public string TrainingNumber { get; set; } = string.Empty;

    public Guid EmployeeId { get; set; }

    /// <summary>Training course name.</summary>
    public string CourseName { get; set; } = string.Empty;

    /// <summary>Training course name in Amharic.</summary>
    public string? CourseNameAm { get; set; }

    /// <summary>Training provider or institution.</summary>
    public string? Provider { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    /// <summary>Training location.</summary>
    public string? Location { get; set; }

    /// <summary>Training cost.</summary>
    public decimal? Cost { get; set; }

    /// <summary>Certificate or qualification obtained.</summary>
    public string? Certificate { get; set; }

    /// <summary>Training notes or description.</summary>
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Employee benefits enrollment (Blueprint section 7).
/// </summary>
public class BenefitEnrollment : TenantEntity
{
    public Guid EmployeeId { get; set; }

    /// <summary>Benefit type (e.g., Health Insurance, Pension, Life Insurance).</summary>
    public string BenefitType { get; set; } = string.Empty;

    /// <summary>Benefit plan name.</summary>
    public string PlanName { get; set; } = string.Empty;

    /// <summary>Benefit plan name in Amharic.</summary>
    public string? PlanNameAm { get; set; }

    /// <summary>Enrollment start date.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Enrollment end date, if applicable.</summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>Monthly contribution amount.</summary>
    public decimal ContributionAmount { get; set; }

    /// <summary>Employer contribution amount.</summary>
    public decimal EmployerContribution { get; set; }

    /// <summary>Whether the enrollment is currently active.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Disciplinary actions and resolutions (Blueprint section 7).
/// </summary>
public class DisciplinaryRecord : TenantEntity
{
    public string RecordNumber { get; set; } = string.Empty;

    public Guid EmployeeId { get; set; }

    public DisciplinarySeverity Severity { get; set; }

    /// <summary>Incident date.</summary>
    public DateOnly IncidentDate { get; set; }

    /// <summary>Description of the incident.</summary>
    public string IncidentDescription { get; set; } = string.Empty;

    /// <summary>Action taken.</summary>
    public string ActionTaken { get; set; } = string.Empty;

    /// <summary>Effective date of the action.</summary>
    public DateOnly EffectiveDate { get; set; }

    /// <summary>Action end date, if applicable (e.g., suspension period).</summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>Person who issued the disciplinary action.</summary>
    public Guid? IssuedByPersonId { get; set; }

    /// <summary>Employee's response or explanation.</summary>
    public string? EmployeeResponse { get; set; }

    /// <summary>Whether the action has been resolved.</summary>
    public bool IsResolved { get; set; }

    /// <summary>Resolution notes.</summary>
    public string? ResolutionNotes { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Salary change history with effective dates (Blueprint section 7).
/// </summary>
public class SalaryHistory : TenantEntity
{
    public Guid EmployeeId { get; set; }

    /// <summary>Previous salary amount.</summary>
    public decimal PreviousSalary { get; set; }

    /// <summary>New salary amount.</summary>
    public decimal NewSalary { get; set; }

    /// <summary>Salary currency.</summary>
    public string Currency { get; set; } = "ETB";

    /// <summary>Effective date of the salary change.</summary>
    public DateOnly EffectiveDate { get; set; }

    /// <summary>Reason for the salary change.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Person who approved the change.</summary>
    public Guid? ApprovedByPersonId { get; set; }

    /// <summary>Additional notes.</summary>
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}
