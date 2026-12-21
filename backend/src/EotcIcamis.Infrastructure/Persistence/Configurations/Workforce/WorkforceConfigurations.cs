using EotcIcamis.Organization.Domain;
using EotcIcamis.Workforce.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Workforce;

/// <summary>
/// Fluent mappings for the workforce module. Every unique key and every reference between
/// tenant-scoped tables is composite with ChurchId (Blueprint sections 2 and 9.5).
/// Cross-module references (PersonId, OrganizationUnitId, PositionId) are identifier-only
/// and carry no foreign key, because a module may not depend on another module's tables.
/// </summary>
public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EmployeeNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.WorkLocation).HasMaxLength(200);
        builder.Property(x => x.Department).HasMaxLength(100);
        builder.Property(x => x.JobTitle).HasMaxLength(200);
        builder.Property(x => x.JobTitleAm).HasMaxLength(200);
        builder.Property(x => x.WorkEmail).HasMaxLength(200);
        builder.Property(x => x.WorkPhone).HasMaxLength(50);
        builder.Property(x => x.EmergencyContactName).HasMaxLength(200);
        builder.Property(x => x.EmergencyContactPhone).HasMaxLength(50);
        builder.Property(x => x.EmergencyContactRelationship).HasMaxLength(100);
        builder.Property(x => x.TerminationReason).HasMaxLength(500);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.PersonId });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // PersonId, OrganizationUnitId, PositionId are cross-module references, no foreign key.
    }
}

public class EmploymentContractConfiguration : IEntityTypeConfiguration<EmploymentContract>
{
    public void Configure(EntityTypeBuilder<EmploymentContract> builder)
    {
        builder.ToTable("employment_contracts", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ContractNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.Property(x => x.SalaryFrequency).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Terms).HasMaxLength(5000);
        builder.HasIndex(x => new { x.ChurchId, x.ContractNumber }).IsUnique();

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("leave_requests", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.ApprovalComments).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.RequestNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.StartDate });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class LeaveBalanceConfiguration : IEntityTypeConfiguration<LeaveBalance>
{
    public void Configure(EntityTypeBuilder<LeaveBalance> builder)
    {
        builder.ToTable("leave_balances", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FiscalYear).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.Type, x.FiscalYear }).IsUnique();

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("attendance_records", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.AttendanceDate }).IsUnique();

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PerformanceReviewConfiguration : IEntityTypeConfiguration<PerformanceReview>
{
    public void Configure(EntityTypeBuilder<PerformanceReview> builder)
    {
        builder.ToTable("performance_reviews", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReviewNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Comments).HasMaxLength(5000);
        builder.Property(x => x.Goals).HasMaxLength(5000);
        builder.Property(x => x.EmployeeResponse).HasMaxLength(5000);
        builder.HasIndex(x => new { x.ChurchId, x.ReviewNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.ReviewDate });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // ReviewerPersonId is a cross-module reference, no foreign key.
    }
}

public class RecruitmentConfiguration : IEntityTypeConfiguration<Recruitment>
{
    public void Configure(EntityTypeBuilder<Recruitment> builder)
    {
        builder.ToTable("recruitments", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RecruitmentNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CandidateName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CandidateEmail).HasMaxLength(200);
        builder.Property(x => x.CandidatePhone).HasMaxLength(50);
        builder.Property(x => x.AppliedPosition).HasMaxLength(200);
        builder.Property(x => x.InterviewNotes).HasMaxLength(5000);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.ChurchId, x.RecruitmentNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.Status });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // PositionId, OrganizationUnitId, HiredEmployeeId are cross-module references, no foreign key.
    }
}

public class TrainingRecordConfiguration : IEntityTypeConfiguration<TrainingRecord>
{
    public void Configure(EntityTypeBuilder<TrainingRecord> builder)
    {
        builder.ToTable("training_records", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TrainingNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CourseName).HasMaxLength(300).IsRequired();
        builder.Property(x => x.CourseNameAm).HasMaxLength(300);
        builder.Property(x => x.Provider).HasMaxLength(200);
        builder.Property(x => x.Location).HasMaxLength(300);
        builder.Property(x => x.Certificate).HasMaxLength(300);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.TrainingNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.StartDate });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BenefitEnrollmentConfiguration : IEntityTypeConfiguration<BenefitEnrollment>
{
    public void Configure(EntityTypeBuilder<BenefitEnrollment> builder)
    {
        builder.ToTable("benefit_enrollments", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BenefitType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PlanName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PlanNameAm).HasMaxLength(200);
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.BenefitType, x.StartDate });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class DisciplinaryRecordConfiguration : IEntityTypeConfiguration<DisciplinaryRecord>
{
    public void Configure(EntityTypeBuilder<DisciplinaryRecord> builder)
    {
        builder.ToTable("disciplinary_records", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RecordNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.IncidentDescription).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.ActionTaken).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.EmployeeResponse).HasMaxLength(2000);
        builder.Property(x => x.ResolutionNotes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.RecordNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.IncidentDate });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // IssuedByPersonId is a cross-module reference, no foreign key.
    }
}

public class SalaryHistoryConfiguration : IEntityTypeConfiguration<SalaryHistory>
{
    public void Configure(EntityTypeBuilder<SalaryHistory> builder)
    {
        builder.ToTable("salary_histories", WorkforceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.EmployeeId, x.EffectiveDate });

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.EmployeeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // ApprovedByPersonId is a cross-module reference, no foreign key.
    }
}
