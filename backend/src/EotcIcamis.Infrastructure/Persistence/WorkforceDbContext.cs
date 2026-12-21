using EotcIcamis.Core.Abstractions;
using EotcIcamis.Workforce.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>workforce</c> schema (Blueprint section 7).</summary>
public class WorkforceDbContext : AppDbContextBase
{
    public const string Schema = "workforce";

    public WorkforceDbContext(DbContextOptions<WorkforceDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Workforce")
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<EmploymentContract> EmploymentContracts => Set<EmploymentContract>();

    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    public DbSet<PerformanceReview> PerformanceReviews => Set<PerformanceReview>();

    public DbSet<Recruitment> Recruitments => Set<Recruitment>();

    public DbSet<TrainingRecord> TrainingRecords => Set<TrainingRecord>();

    public DbSet<BenefitEnrollment> BenefitEnrollments => Set<BenefitEnrollment>();

    public DbSet<DisciplinaryRecord> DisciplinaryRecords => Set<DisciplinaryRecord>();

    public DbSet<SalaryHistory> SalaryHistories => Set<SalaryHistory>();
}
