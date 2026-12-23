using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.WebApi.Authorization;
using EotcIcamis.Workforce.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static class WorkforceEndpoints
{
    public sealed record SaveEmployeeRequest(
        string? EmployeeNumber,
        Guid PersonId,
        Guid? OrganizationUnitId,
        Guid? PositionId,
        EmploymentStatus Status,
        DateOnly HireDate,
        DateOnly? TerminationDate = null,
        string? TerminationReason = null,
        string? WorkLocation = null,
        string? Department = null,
        string? JobTitle = null,
        string? JobTitleAm = null,
        string? WorkEmail = null,
        string? WorkPhone = null,
        string? EmergencyContactName = null,
        string? EmergencyContactPhone = null,
        string? EmergencyContactRelationship = null,
        string? Notes = null);

    public sealed record SaveContractRequest(
        string? ContractNumber,
        Guid EmployeeId,
        ContractType Type,
        DateOnly StartDate,
        DateOnly? EndDate,
        decimal Salary,
        string? Currency = "ETB",
        string? SalaryFrequency = "Monthly",
        decimal HoursPerWeek = 40m,
        string? Terms = null);

    public sealed record SaveLeaveBalanceRequest(
        Guid EmployeeId,
        LeaveType Type,
        string FiscalYear,
        decimal AccruedDays,
        decimal CarriedForwardDays = 0m,
        decimal TakenDays = 0m);

    public sealed record CreateLeaveRequest(
        string? RequestNumber,
        Guid EmployeeId,
        LeaveType Type,
        DateOnly StartDate,
        DateOnly EndDate,
        decimal DaysRequested,
        string? Reason = null);

    public sealed record LeaveDecisionRequest(string? Comments = null);

    public sealed record SaveAttendanceRequest(
        Guid EmployeeId,
        DateOnly AttendanceDate,
        TimeOnly? CheckInTime = null,
        TimeOnly? CheckOutTime = null,
        decimal? HoursWorked = null,
        bool IsOnLeave = false,
        bool IsApproved = false,
        string? Notes = null);

    public sealed record CreateSalaryChangeRequest(
        Guid EmployeeId,
        decimal PreviousSalary,
        decimal NewSalary,
        string? Currency,
        DateOnly EffectiveDate,
        string Reason,
        Guid? ApprovedByPersonId = null,
        string? Notes = null);

    public sealed record CreatePerformanceReviewRequest(
        string? ReviewNumber,
        Guid EmployeeId,
        DateOnly PeriodStartDate,
        DateOnly PeriodEndDate,
        DateOnly ReviewDate,
        Guid? ReviewerPersonId,
        PerformanceRating OverallRating,
        string? Comments = null,
        string? Goals = null,
        string? EmployeeResponse = null);

    public sealed record CreateRecruitmentRequest(
        string? RecruitmentNumber,
        Guid? PositionId,
        Guid? OrganizationUnitId,
        string CandidateName,
        string? CandidateEmail,
        string? CandidatePhone,
        string? AppliedPosition,
        DateOnly ApplicationDate,
        DateOnly? InterviewDate = null,
        string? InterviewNotes = null);

    public sealed record UpdateRecruitmentStatusRequest(
        RecruitmentStatus Status,
        Guid? HiredEmployeeId = null,
        DateOnly? InterviewDate = null,
        string? InterviewNotes = null,
        string? RejectionReason = null);

    public sealed record CreateTrainingRequest(
        string? TrainingNumber,
        Guid EmployeeId,
        string CourseName,
        string? CourseNameAm,
        string? Provider,
        DateOnly StartDate,
        DateOnly EndDate,
        string? Location = null,
        decimal? Cost = null,
        string? Certificate = null,
        string? Notes = null);

    public sealed record CreateBenefitRequest(
        Guid EmployeeId,
        string BenefitType,
        string PlanName,
        string? PlanNameAm,
        DateOnly StartDate,
        DateOnly? EndDate,
        decimal ContributionAmount,
        decimal EmployerContribution);

    public sealed record EndBenefitRequest(DateOnly EndDate);

    public sealed record CreateDisciplinaryRequest(
        string? RecordNumber,
        Guid EmployeeId,
        DisciplinarySeverity Severity,
        DateOnly IncidentDate,
        string IncidentDescription,
        string ActionTaken,
        DateOnly EffectiveDate,
        DateOnly? EndDate = null,
        Guid? IssuedByPersonId = null,
        string? EmployeeResponse = null);

    public sealed record ResolveDisciplinaryRequest(string? ResolutionNotes = null);

    private static IResult Invalid(string message) => Results.Problem(detail: message, statusCode: 400);
    private static bool ValidText(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max;
    private static bool OptionalText(string? value, int max) => value is null || value.Length <= max;
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static async Task<(bool Ok, string? Number, string? Error, int StatusCode)> ResolveDocumentNumberAsync(
        string? supplied,
        string documentType,
        string prefix,
        DateOnly referenceDate,
        Guid churchId,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        CancellationToken ct)
    {
        var trimmed = Clean(supplied);
        if (trimmed is not null)
        {
            return trimmed.Length <= 30
                ? (true, trimmed, null, 200)
                : (false, null, "Document number must be at most 30 characters.", 400);
        }

        var period = await platformDb.FiscalPeriods
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.ChurchId == churchId && p.StartDate <= referenceDate && p.EndDate >= referenceDate, ct);

        if (period is null)
        {
            return (false, null, $"No fiscal period covers {referenceDate:yyyy-MM-dd}. Create an open fiscal period or supply a number explicitly.", 409);
        }

        if (!period.IsOpenForPosting)
        {
            return (false, null, $"Fiscal period '{period.Name}' is {period.State} and is not open for numbering.", 409);
        }

        if (await sequences.PeekAsync(churchId, documentType, period.Id, ct) is null)
        {
            await sequences.ConfigureAsync(churchId, documentType, period.Id, prefix, 4, 1, ct);
        }

        var next = await sequences.NextAsync(churchId, documentType, period.Id, ct);
        return (true, next, null, 200);
    }

    public static IEndpointRouteBuilder MapWorkforceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workforce").WithTags("Workforce / HR").RequireAuthorization();

        MapEmployees(group);
        MapContracts(group);
        MapLeave(group);
        MapAttendance(group);
        MapSalaryAndReviews(group);
        MapTalentAndCompliance(group);

        return app;
    }

    private static void MapEmployees(RouteGroupBuilder group)
    {
        group.MapGet("/employees", async (WorkforceDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Employees.OrderBy(e => e.EmployeeNumber).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.WorkforceEmployees, PermissionAction.View);

        group.MapGet("/employees/{id:guid}", async (Guid id, WorkforceDbContext db, CancellationToken ct) =>
        {
            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            return employee is null ? Results.NotFound() : Results.Ok(employee);
        }).RequirePermission(WellKnownPages.WorkforceEmployees, PermissionAction.View);

        group.MapPost("/employees", async (
            SaveEmployeeRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IPersonDirectory people,
            IOrganizationDirectory units,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (r.HireDate == default || !Enum.IsDefined(r.Status)) return Invalid("Provide a valid hire date and employment status.");
            if (r.TerminationDate is { } term && term < r.HireDate) return Invalid("Termination date cannot precede hire date.");
            if (!OptionalText(r.WorkLocation, 200) || !OptionalText(r.Department, 100) || !OptionalText(r.JobTitle, 200)
                || !OptionalText(r.JobTitleAm, 200) || !OptionalText(r.WorkEmail, 200) || !OptionalText(r.WorkPhone, 50)
                || !OptionalText(r.EmergencyContactName, 200) || !OptionalText(r.EmergencyContactPhone, 50)
                || !OptionalText(r.EmergencyContactRelationship, 100) || !OptionalText(r.TerminationReason, 500)
                || !OptionalText(r.Notes, 2000))
                return Invalid("One or more employee fields exceed the maximum length.");

            if (!await people.PersonExistsAsync(r.PersonId, ct)) return Invalid("Person not found.");
            if (r.OrganizationUnitId is { } unitId && !await units.UnitExistsAsync(churchId, unitId, ct))
                return Invalid("Organization unit not found.");

            var numRes = await ResolveDocumentNumberAsync(r.EmployeeNumber, "WORKFORCE_EMPLOYEE", "EMP-", r.HireDate, churchId, platformDb, sequences, ct);
            if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);

            if (await db.Employees.AnyAsync(e => e.EmployeeNumber == numRes.Number!, ct))
                return Results.Conflict("Employee number already exists.");

            var item = new Employee
            {
                EmployeeNumber = numRes.Number!,
                PersonId = r.PersonId,
                OrganizationUnitId = r.OrganizationUnitId,
                PositionId = r.PositionId,
                Status = r.Status,
                HireDate = r.HireDate,
                TerminationDate = r.TerminationDate,
                TerminationReason = Clean(r.TerminationReason),
                WorkLocation = Clean(r.WorkLocation),
                Department = Clean(r.Department),
                JobTitle = Clean(r.JobTitle),
                JobTitleAm = Clean(r.JobTitleAm),
                WorkEmail = Clean(r.WorkEmail),
                WorkPhone = Clean(r.WorkPhone),
                EmergencyContactName = Clean(r.EmergencyContactName),
                EmergencyContactPhone = Clean(r.EmergencyContactPhone),
                EmergencyContactRelationship = Clean(r.EmergencyContactRelationship),
                Notes = Clean(r.Notes),
            };
            db.Employees.Add(item);
            await db.SaveChangesAsync(ct);

            await audit.WriteAsync(new AuditRecord("Created", nameof(Employee), item.Id.ToString(), churchId, null, null, null,
                $"{{\"employeeNumber\":\"{item.EmployeeNumber}\",\"personId\":\"{item.PersonId}\"}}"), ct);

            return Results.Created($"/api/workforce/employees/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceEmployees, PermissionAction.Create);

        group.MapPut("/employees/{id:guid}", async (
            Guid id,
            SaveEmployeeRequest r,
            WorkforceDbContext db,
            IOrganizationDirectory units,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (!Enum.IsDefined(r.Status)) return Invalid("Invalid employment status.");
            if (r.TerminationDate is { } term && term < r.HireDate) return Invalid("Termination date cannot precede hire date.");
            if (r.OrganizationUnitId is { } unitId && !await units.UnitExistsAsync(churchId, unitId, ct))
                return Invalid("Organization unit not found.");

            item.OrganizationUnitId = r.OrganizationUnitId;
            item.PositionId = r.PositionId;
            item.Status = r.Status;
            item.TerminationDate = r.TerminationDate;
            item.TerminationReason = Clean(r.TerminationReason);
            item.WorkLocation = Clean(r.WorkLocation);
            item.Department = Clean(r.Department);
            item.JobTitle = Clean(r.JobTitle);
            item.JobTitleAm = Clean(r.JobTitleAm);
            item.WorkEmail = Clean(r.WorkEmail);
            item.WorkPhone = Clean(r.WorkPhone);
            item.EmergencyContactName = Clean(r.EmergencyContactName);
            item.EmergencyContactPhone = Clean(r.EmergencyContactPhone);
            item.EmergencyContactRelationship = Clean(r.EmergencyContactRelationship);
            item.Notes = Clean(r.Notes);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.WorkforceEmployees, PermissionAction.Edit);

        group.MapDelete("/employees/{id:guid}", async (
            Guid id,
            WorkforceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (item is null) return Results.NotFound();
            item.IsActive = false;
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Deactivated", nameof(Employee), item.Id.ToString(), churchId, null, null, null, null), ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.WorkforceEmployees, PermissionAction.Delete);
    }

    private static void MapContracts(RouteGroupBuilder group)
    {
        group.MapGet("/contracts", async (Guid? employeeId, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.EmploymentContracts.AsQueryable();
            if (employeeId is { } id) query = query.Where(c => c.EmployeeId == id);
            return Results.Ok(await query.OrderByDescending(c => c.StartDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceContracts, PermissionAction.View);

        group.MapPost("/contracts", async (
            SaveContractRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!Enum.IsDefined(r.Type) || r.StartDate == default || r.Salary < 0 || r.HoursPerWeek <= 0)
                return Invalid("Check contract type, start date, salary, and hours per week.");
            if (r.EndDate is { } end && end < r.StartDate) return Invalid("End date cannot precede start date.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var numRes = await ResolveDocumentNumberAsync(r.ContractNumber, "WORKFORCE_CONTRACT", "CON-", r.StartDate, churchId, platformDb, sequences, ct);
            if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
            if (await db.EmploymentContracts.AnyAsync(c => c.ContractNumber == numRes.Number!, ct))
                return Results.Conflict("Contract number already exists.");

            var item = new EmploymentContract
            {
                ContractNumber = numRes.Number!,
                EmployeeId = r.EmployeeId,
                Type = r.Type,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                Salary = r.Salary,
                Currency = Clean(r.Currency) ?? "ETB",
                SalaryFrequency = Clean(r.SalaryFrequency) ?? "Monthly",
                HoursPerWeek = r.HoursPerWeek,
                Terms = Clean(r.Terms),
            };
            db.EmploymentContracts.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/workforce/contracts/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceContracts, PermissionAction.Create);
    }

    private static void MapLeave(RouteGroupBuilder group)
    {
        group.MapGet("/leave-balances", async (Guid? employeeId, string? fiscalYear, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.LeaveBalances.AsQueryable();
            if (employeeId is { } id) query = query.Where(b => b.EmployeeId == id);
            if (!string.IsNullOrWhiteSpace(fiscalYear)) query = query.Where(b => b.FiscalYear == fiscalYear.Trim());
            return Results.Ok(await query.OrderByDescending(b => b.FiscalYear).ThenBy(b => b.Type).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceLeave, PermissionAction.View);

        group.MapPut("/leave-balances", async (SaveLeaveBalanceRequest r, WorkforceDbContext db, CancellationToken ct) =>
        {
            if (!Enum.IsDefined(r.Type) || !ValidText(r.FiscalYear, 20) || r.AccruedDays < 0 || r.CarriedForwardDays < 0 || r.TakenDays < 0)
                return Invalid("Check leave balance values.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var fy = r.FiscalYear.Trim();
            var item = await db.LeaveBalances.FirstOrDefaultAsync(b => b.EmployeeId == r.EmployeeId && b.Type == r.Type && b.FiscalYear == fy, ct);
            if (item is null)
            {
                item = new LeaveBalance { EmployeeId = r.EmployeeId, Type = r.Type, FiscalYear = fy };
                db.LeaveBalances.Add(item);
            }

            item.AccruedDays = r.AccruedDays;
            item.CarriedForwardDays = r.CarriedForwardDays;
            item.TakenDays = r.TakenDays;
            item.RemainingDays = r.AccruedDays + r.CarriedForwardDays - r.TakenDays;
            await db.SaveChangesAsync(ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.WorkforceLeave, PermissionAction.Edit);

        group.MapGet("/leave-requests", async (Guid? employeeId, LeaveStatus? status, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.LeaveRequests.AsQueryable();
            if (employeeId is { } id) query = query.Where(l => l.EmployeeId == id);
            if (status is { } s) query = query.Where(l => l.Status == s);
            return Results.Ok(await query.OrderByDescending(l => l.StartDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceLeave, PermissionAction.View);

        group.MapPost("/leave-requests", async (
            CreateLeaveRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!Enum.IsDefined(r.Type) || r.StartDate == default || r.EndDate < r.StartDate || r.DaysRequested <= 0 || !OptionalText(r.Reason, 1000))
                return Invalid("Check leave type, dates, and days requested.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var numRes = await ResolveDocumentNumberAsync(r.RequestNumber, "WORKFORCE_LEAVE", "LVR-", r.StartDate, churchId, platformDb, sequences, ct);
            if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
            if (await db.LeaveRequests.AnyAsync(l => l.RequestNumber == numRes.Number!, ct))
                return Results.Conflict("Leave request number already exists.");

            var item = new LeaveRequest
            {
                RequestNumber = numRes.Number!,
                EmployeeId = r.EmployeeId,
                Type = r.Type,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                DaysRequested = r.DaysRequested,
                Reason = Clean(r.Reason),
                Status = LeaveStatus.Pending,
            };
            db.LeaveRequests.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/workforce/leave-requests/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceLeave, PermissionAction.Create);

        group.MapPost("/leave-requests/{id:guid}/approve", async (
            Guid id,
            LeaveDecisionRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            IAuditLog audit,
            IClock clock,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status != LeaveStatus.Pending) return Results.Conflict($"Leave request is already {item.Status}.");

            item.Status = LeaveStatus.Approved;
            item.ApprovedByUserId = user.UserId;
            item.ApprovedAtUtc = clock.UtcNow;
            item.ApprovalComments = Clean(r.Comments);

            var period = await platformDb.FiscalPeriods
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ChurchId == churchId && p.StartDate <= item.StartDate && p.EndDate >= item.StartDate, ct);
            if (period is not null)
            {
                var balance = await db.LeaveBalances
                    .FirstOrDefaultAsync(b => b.EmployeeId == item.EmployeeId && b.Type == item.Type && b.FiscalYear == period.FiscalYear, ct);
                if (balance is not null)
                {
                    balance.TakenDays += item.DaysRequested;
                    balance.RemainingDays = balance.AccruedDays + balance.CarriedForwardDays - balance.TakenDays;
                }
            }

            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Approved", nameof(LeaveRequest), item.Id.ToString(), churchId, null, null, null,
                $"{{\"requestNumber\":\"{item.RequestNumber}\",\"daysRequested\":{item.DaysRequested}}}"), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.WorkforceLeave, PermissionAction.Approve);

        group.MapPost("/leave-requests/{id:guid}/reject", async (
            Guid id,
            LeaveDecisionRequest r,
            WorkforceDbContext db,
            IAuditLog audit,
            IClock clock,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status != LeaveStatus.Pending) return Results.Conflict($"Leave request is already {item.Status}.");

            item.Status = LeaveStatus.Rejected;
            item.ApprovedByUserId = user.UserId;
            item.ApprovedAtUtc = clock.UtcNow;
            item.ApprovalComments = Clean(r.Comments);
            await db.SaveChangesAsync(ct);

            await audit.WriteAsync(new AuditRecord("Rejected", nameof(LeaveRequest), item.Id.ToString(), churchId, null, null, null,
                $"{{\"requestNumber\":\"{item.RequestNumber}\"}}"), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.WorkforceLeave, PermissionAction.Reject);
    }

    private static void MapAttendance(RouteGroupBuilder group)
    {
        group.MapGet("/attendance", async (Guid? employeeId, DateOnly? date, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.AttendanceRecords.AsQueryable();
            if (employeeId is { } id) query = query.Where(a => a.EmployeeId == id);
            if (date is { } d) query = query.Where(a => a.AttendanceDate == d);
            return Results.Ok(await query.OrderByDescending(a => a.AttendanceDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceAttendance, PermissionAction.View);

        group.MapPost("/attendance", async (SaveAttendanceRequest r, WorkforceDbContext db, CancellationToken ct) =>
        {
            if (r.AttendanceDate == default || !OptionalText(r.Notes, 500))
                return Invalid("Provide a valid attendance date.");
            if (r.CheckInTime is { } ci && r.CheckOutTime is { } co && co < ci)
                return Invalid("Check-out time cannot precede check-in time.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var hours = r.HoursWorked ?? (r.CheckInTime is { } tIn && r.CheckOutTime is { } tOut
                ? Math.Round((decimal)(tOut - tIn).TotalHours, 2)
                : 0m);

            var existing = await db.AttendanceRecords
                .FirstOrDefaultAsync(a => a.EmployeeId == r.EmployeeId && a.AttendanceDate == r.AttendanceDate, ct);
            if (existing is null)
            {
                existing = new AttendanceRecord { EmployeeId = r.EmployeeId, AttendanceDate = r.AttendanceDate };
                db.AttendanceRecords.Add(existing);
            }

            existing.CheckInTime = r.CheckInTime;
            existing.CheckOutTime = r.CheckOutTime;
            existing.HoursWorked = hours;
            existing.IsOnLeave = r.IsOnLeave;
            existing.IsApproved = r.IsApproved;
            existing.Notes = Clean(r.Notes);
            await db.SaveChangesAsync(ct);
            return Results.Ok(existing);
        }).RequirePermission(WellKnownPages.WorkforceAttendance, PermissionAction.Create);
    }

    private static void MapSalaryAndReviews(RouteGroupBuilder group)
    {
        group.MapGet("/salary-history", async (Guid? employeeId, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.SalaryHistories.AsQueryable();
            if (employeeId is { } id) query = query.Where(s => s.EmployeeId == id);
            return Results.Ok(await query.OrderByDescending(s => s.EffectiveDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceSalary, PermissionAction.View);

        group.MapPost("/salary-history", async (
            CreateSalaryChangeRequest r,
            WorkforceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (r.PreviousSalary < 0 || r.NewSalary < 0 || r.EffectiveDate == default || !ValidText(r.Reason, 500) || !OptionalText(r.Notes, 2000))
                return Invalid("Check salary amounts, effective date, and reason.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var item = new SalaryHistory
            {
                EmployeeId = r.EmployeeId,
                PreviousSalary = r.PreviousSalary,
                NewSalary = r.NewSalary,
                Currency = Clean(r.Currency) ?? "ETB",
                EffectiveDate = r.EffectiveDate,
                Reason = r.Reason.Trim(),
                ApprovedByPersonId = r.ApprovedByPersonId,
                Notes = Clean(r.Notes),
            };
            db.SalaryHistories.Add(item);
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("SalaryChanged", nameof(SalaryHistory), item.Id.ToString(), churchId, null, null,
                $"{{\"salary\":{item.PreviousSalary}}}", $"{{\"salary\":{item.NewSalary}}}"), ct);
            return Results.Created($"/api/workforce/salary-history/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceSalary, PermissionAction.Create);

        group.MapGet("/performance-reviews", async (Guid? employeeId, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.PerformanceReviews.AsQueryable();
            if (employeeId is { } id) query = query.Where(p => p.EmployeeId == id);
            return Results.Ok(await query.OrderByDescending(p => p.ReviewDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforcePerformance, PermissionAction.View);

        group.MapPost("/performance-reviews", async (
            CreatePerformanceReviewRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!Enum.IsDefined(r.OverallRating) || r.ReviewDate == default || r.PeriodEndDate < r.PeriodStartDate)
                return Invalid("Check performance review dates and rating.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var numRes = await ResolveDocumentNumberAsync(r.ReviewNumber, "WORKFORCE_REVIEW", "REV-", r.ReviewDate, churchId, platformDb, sequences, ct);
            if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);

            var item = new PerformanceReview
            {
                ReviewNumber = numRes.Number!,
                EmployeeId = r.EmployeeId,
                PeriodStartDate = r.PeriodStartDate,
                PeriodEndDate = r.PeriodEndDate,
                ReviewDate = r.ReviewDate,
                ReviewerPersonId = r.ReviewerPersonId,
                OverallRating = r.OverallRating,
                Comments = Clean(r.Comments),
                Goals = Clean(r.Goals),
                EmployeeResponse = Clean(r.EmployeeResponse),
            };
            db.PerformanceReviews.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/workforce/performance-reviews/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforcePerformance, PermissionAction.Create);
    }

    private static void MapTalentAndCompliance(RouteGroupBuilder group)
    {
        group.MapGet("/recruitment", async (WorkforceDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Recruitments.OrderByDescending(r => r.ApplicationDate).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.WorkforceRecruitment, PermissionAction.View);

        group.MapPost("/recruitment", async (
            CreateRecruitmentRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!ValidText(r.CandidateName, 200) || r.ApplicationDate == default)
                return Invalid("Provide a valid candidate name and application date.");

            var numRes = await ResolveDocumentNumberAsync(r.RecruitmentNumber, "WORKFORCE_RECRUITMENT", "REC-", r.ApplicationDate, churchId, platformDb, sequences, ct);
            if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);

            var item = new Recruitment
            {
                RecruitmentNumber = numRes.Number!,
                PositionId = r.PositionId,
                OrganizationUnitId = r.OrganizationUnitId,
                CandidateName = r.CandidateName.Trim(),
                CandidateEmail = Clean(r.CandidateEmail),
                CandidatePhone = Clean(r.CandidatePhone),
                AppliedPosition = Clean(r.AppliedPosition),
                ApplicationDate = r.ApplicationDate,
                InterviewDate = r.InterviewDate,
                InterviewNotes = Clean(r.InterviewNotes),
            };
            db.Recruitments.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/workforce/recruitment/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceRecruitment, PermissionAction.Create);

        group.MapPut("/recruitment/{id:guid}/status", async (Guid id, UpdateRecruitmentStatusRequest r, WorkforceDbContext db, CancellationToken ct) =>
        {
            var item = await db.Recruitments.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (!Enum.IsDefined(r.Status)) return Invalid("Invalid recruitment status.");
            item.Status = r.Status;
            item.HiredEmployeeId = r.HiredEmployeeId ?? item.HiredEmployeeId;
            item.InterviewDate = r.InterviewDate ?? item.InterviewDate;
            item.InterviewNotes = Clean(r.InterviewNotes) ?? item.InterviewNotes;
            item.RejectionReason = Clean(r.RejectionReason) ?? item.RejectionReason;
            await db.SaveChangesAsync(ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.WorkforceRecruitment, PermissionAction.Edit);

        group.MapGet("/training", async (Guid? employeeId, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.TrainingRecords.AsQueryable();
            if (employeeId is { } id) query = query.Where(t => t.EmployeeId == id);
            return Results.Ok(await query.OrderByDescending(t => t.StartDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceTraining, PermissionAction.View);

        group.MapPost("/training", async (
            CreateTrainingRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!ValidText(r.CourseName, 300) || r.StartDate == default || r.EndDate < r.StartDate)
                return Invalid("Check course name and training dates.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var numRes = await ResolveDocumentNumberAsync(r.TrainingNumber, "WORKFORCE_TRAINING", "TRN-", r.StartDate, churchId, platformDb, sequences, ct);
            if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);

            var item = new TrainingRecord
            {
                TrainingNumber = numRes.Number!,
                EmployeeId = r.EmployeeId,
                CourseName = r.CourseName.Trim(),
                CourseNameAm = Clean(r.CourseNameAm),
                Provider = Clean(r.Provider),
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                Location = Clean(r.Location),
                Cost = r.Cost,
                Certificate = Clean(r.Certificate),
                Notes = Clean(r.Notes),
            };
            db.TrainingRecords.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/workforce/training/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceTraining, PermissionAction.Create);

        group.MapGet("/benefits", async (Guid? employeeId, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.BenefitEnrollments.AsQueryable();
            if (employeeId is { } id) query = query.Where(b => b.EmployeeId == id);
            return Results.Ok(await query.OrderByDescending(b => b.StartDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceBenefits, PermissionAction.View);

        group.MapPost("/benefits", async (CreateBenefitRequest r, WorkforceDbContext db, CancellationToken ct) =>
        {
            if (!ValidText(r.BenefitType, 100) || !ValidText(r.PlanName, 200) || r.StartDate == default
                || r.ContributionAmount < 0 || r.EmployerContribution < 0)
                return Invalid("Check benefit enrollment fields.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var item = new BenefitEnrollment
            {
                EmployeeId = r.EmployeeId,
                BenefitType = r.BenefitType.Trim(),
                PlanName = r.PlanName.Trim(),
                PlanNameAm = Clean(r.PlanNameAm),
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                ContributionAmount = r.ContributionAmount,
                EmployerContribution = r.EmployerContribution,
            };
            db.BenefitEnrollments.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/workforce/benefits/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceBenefits, PermissionAction.Create);

        group.MapPut("/benefits/{id:guid}/end", async (Guid id, EndBenefitRequest r, WorkforceDbContext db, CancellationToken ct) =>
        {
            var item = await db.BenefitEnrollments.FirstOrDefaultAsync(b => b.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (r.EndDate < item.StartDate) return Invalid("End date cannot precede start date.");
            item.EndDate = r.EndDate;
            item.IsActive = false;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.WorkforceBenefits, PermissionAction.Edit);

        group.MapGet("/disciplinary", async (Guid? employeeId, WorkforceDbContext db, CancellationToken ct) =>
        {
            var query = db.DisciplinaryRecords.AsQueryable();
            if (employeeId is { } id) query = query.Where(d => d.EmployeeId == id);
            return Results.Ok(await query.OrderByDescending(d => d.IncidentDate).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.WorkforceDisciplinary, PermissionAction.View);

        group.MapPost("/disciplinary", async (
            CreateDisciplinaryRequest r,
            WorkforceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!Enum.IsDefined(r.Severity) || r.IncidentDate == default || r.EffectiveDate == default
                || !ValidText(r.IncidentDescription, 2000) || !ValidText(r.ActionTaken, 1000))
                return Invalid("Check disciplinary record fields.");
            if (!await db.Employees.AnyAsync(e => e.Id == r.EmployeeId, ct)) return Invalid("Employee not found.");

            var numRes = await ResolveDocumentNumberAsync(r.RecordNumber, "WORKFORCE_DISCIPLINARY", "DIS-", r.IncidentDate, churchId, platformDb, sequences, ct);
            if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);

            var item = new DisciplinaryRecord
            {
                RecordNumber = numRes.Number!,
                EmployeeId = r.EmployeeId,
                Severity = r.Severity,
                IncidentDate = r.IncidentDate,
                IncidentDescription = r.IncidentDescription.Trim(),
                ActionTaken = r.ActionTaken.Trim(),
                EffectiveDate = r.EffectiveDate,
                EndDate = r.EndDate,
                IssuedByPersonId = r.IssuedByPersonId,
                EmployeeResponse = Clean(r.EmployeeResponse),
            };
            db.DisciplinaryRecords.Add(item);
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Created", nameof(DisciplinaryRecord), item.Id.ToString(), churchId, null, null, null,
                $"{{\"recordNumber\":\"{item.RecordNumber}\",\"severity\":\"{item.Severity}\"}}"), ct);
            return Results.Created($"/api/workforce/disciplinary/{item.Id}", item);
        }).RequirePermission(WellKnownPages.WorkforceDisciplinary, PermissionAction.Create);

        group.MapPut("/disciplinary/{id:guid}/resolve", async (Guid id, ResolveDisciplinaryRequest r, WorkforceDbContext db, CancellationToken ct) =>
        {
            var item = await db.DisciplinaryRecords.FirstOrDefaultAsync(d => d.Id == id, ct);
            if (item is null) return Results.NotFound();
            item.IsResolved = true;
            item.ResolutionNotes = Clean(r.ResolutionNotes);
            await db.SaveChangesAsync(ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.WorkforceDisciplinary, PermissionAction.Edit);
    }
}
