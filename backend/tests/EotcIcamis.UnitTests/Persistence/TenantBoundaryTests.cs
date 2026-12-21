using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EotcIcamis.UnitTests.Persistence;

/// <summary>
/// Tests the centralized write-side tenant boundary in <see cref="AppDbContextBase"/> (Blueprint
/// sections 2 and 9.5). The read-side rule is the query filter; these cover the write side, which is
/// what keeps a request from creating or moving data across the church boundary.
/// </summary>
public class TenantBoundaryTests
{
    private static readonly Guid ChurchA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ChurchB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task A_new_tenant_row_inherits_the_request_church()
    {
        await using var db = CreateContext(churchId: ChurchA);
        var probe = new TenantProbe { Name = "Finance" };
        db.Probes.Add(probe);

        await db.SaveChangesAsync();

        Assert.Equal(ChurchA, probe.ChurchId);
    }

    [Fact]
    public async Task A_new_tenant_row_without_a_request_church_is_rejected()
    {
        await using var db = CreateContext(churchId: null);
        db.Probes.Add(new TenantProbe { Name = "Finance" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task A_write_into_another_church_is_rejected()
    {
        await using var db = CreateContext(churchId: ChurchA);
        db.Probes.Add(new TenantProbe { Name = "Finance", ChurchId = ChurchB });

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task A_non_tenant_entity_is_not_bound_by_the_church_rule()
    {
        await using var db = CreateContext(churchId: null);
        db.Globals.Add(new GlobalProbe { Name = "Catalogue" });

        await db.SaveChangesAsync();

        Assert.Single(db.Globals);
    }

    [Fact]
    public void A_new_entity_is_identified_by_a_generated_guid()
    {
        var probe = new TenantProbe();

        Assert.NotEqual(Guid.Empty, probe.Id);
    }

    private static TestDbContext CreateContext(Guid? churchId)
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase($"tenant-boundary-{Guid.NewGuid()}")
            .Options;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "Host=unused;Database=unused",
            })
            .Build();

        return new TestDbContext(options, new StubCurrentUser(churchId), new StubClock(), new UnitOfWork(configuration));
    }

    private sealed class TestDbContext : AppDbContextBase
    {
        public TestDbContext(
            DbContextOptions<TestDbContext> options,
            ICurrentUser currentUser,
            IClock clock,
            UnitOfWork unitOfWork)
            : base(options, currentUser, clock, unitOfWork, "EotcIcamis.UnitTests.Persistence")
        {
        }

        public DbSet<TenantProbe> Probes => Set<TenantProbe>();

        public DbSet<GlobalProbe> Globals => Set<GlobalProbe>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<TenantProbe>().ToTable("tenant_probes");
            modelBuilder.Entity<GlobalProbe>().ToTable("global_probes");
        }
    }

    private sealed class TenantProbe : TenantEntity
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class GlobalProbe : Entity
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class StubCurrentUser : ICurrentUser
    {
        public StubCurrentUser(Guid? churchId) => ChurchId = churchId;

        public Guid? UserId => Guid.Parse("33333333-3333-3333-3333-333333333333");

        public Guid? ChurchId { get; }

        public string? UserName => "tester";

        public bool IsAuthenticated => ChurchId is not null;
    }

    private sealed class StubClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
    }
}
