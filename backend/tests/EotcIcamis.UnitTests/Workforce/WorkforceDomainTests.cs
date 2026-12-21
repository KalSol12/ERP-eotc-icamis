using EotcIcamis.Workforce.Domain;

namespace EotcIcamis.UnitTests.Workforce;

public class WorkforceDomainTests
{
    [Fact]
    public void Employee_CanBeCreated()
    {
        var employee = new Employee
        {
            ChurchId = Guid.NewGuid(),
            EmployeeNumber = "EMP-001",
            PersonId = Guid.NewGuid(),
            Status = EmploymentStatus.Active,
            HireDate = new DateOnly(2024, 1, 1),
            JobTitle = "Software Developer",
        };

        Assert.Equal("EMP-001", employee.EmployeeNumber);
        Assert.Equal(EmploymentStatus.Active, employee.Status);
        Assert.Equal(new DateOnly(2024, 1, 1), employee.HireDate);
        Assert.Equal("Software Developer", employee.JobTitle);
    }

    [Fact]
    public void EmploymentContract_CanBeCreated()
    {
        var contract = new EmploymentContract
        {
            ChurchId = Guid.NewGuid(),
            ContractNumber = "CTR-001",
            EmployeeId = Guid.NewGuid(),
            Type = ContractType.Permanent,
            StartDate = new DateOnly(2024, 1, 1),
            Salary = 50000m,
            Currency = "ETB",
        };

        Assert.Equal("CTR-001", contract.ContractNumber);
        Assert.Equal(ContractType.Permanent, contract.Type);
        Assert.Equal(50000m, contract.Salary);
        Assert.Equal("ETB", contract.Currency);
    }

    [Fact]
    public void LeaveRequest_CanBeCreated()
    {
        var leave = new LeaveRequest
        {
            ChurchId = Guid.NewGuid(),
            RequestNumber = "LR-001",
            EmployeeId = Guid.NewGuid(),
            Type = LeaveType.Annual,
            StartDate = new DateOnly(2026, 7, 1),
            EndDate = new DateOnly(2026, 7, 5),
            DaysRequested = 5m,
            Status = LeaveStatus.Pending,
        };

        Assert.Equal("LR-001", leave.RequestNumber);
        Assert.Equal(LeaveType.Annual, leave.Type);
        Assert.Equal(5m, leave.DaysRequested);
        Assert.Equal(LeaveStatus.Pending, leave.Status);
    }

    [Fact]
    public void PerformanceReview_CanBeCreated()
    {
        var review = new PerformanceReview
        {
            ChurchId = Guid.NewGuid(),
            ReviewNumber = "PR-001",
            EmployeeId = Guid.NewGuid(),
            PeriodStartDate = new DateOnly(2025, 1, 1),
            PeriodEndDate = new DateOnly(2025, 12, 31),
            ReviewDate = new DateOnly(2026, 1, 15),
            OverallRating = PerformanceRating.MeetsExpectations,
        };

        Assert.Equal("PR-001", review.ReviewNumber);
        Assert.Equal(PerformanceRating.MeetsExpectations, review.OverallRating);
    }
}
