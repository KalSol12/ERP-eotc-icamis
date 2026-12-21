using EotcIcamis.Platform.Domain;

namespace EotcIcamis.UnitTests.Platform;

/// <summary>
/// Guards the fiscal period state machine of Blueprint section 13.2: the forward transitions of the
/// year-end close under the ordinary edit permission, the separately gated reopen, and the rule that
/// a Locked or Closed period accepts no posting.
/// </summary>
public class FiscalPeriodTransitionTests
{
    [Theory]
    [InlineData(FiscalPeriodState.Open, FiscalPeriodState.Closing)]
    [InlineData(FiscalPeriodState.Closing, FiscalPeriodState.Locked)]
    [InlineData(FiscalPeriodState.Closing, FiscalPeriodState.Open)]
    [InlineData(FiscalPeriodState.Locked, FiscalPeriodState.Closed)]
    public void The_close_advances_along_the_defined_path(FiscalPeriodState from, FiscalPeriodState to)
    {
        Assert.True(FiscalPeriod.CanAdvance(from, to));
    }

    [Theory]
    [InlineData(FiscalPeriodState.Open, FiscalPeriodState.Locked)]
    [InlineData(FiscalPeriodState.Open, FiscalPeriodState.Closed)]
    [InlineData(FiscalPeriodState.Locked, FiscalPeriodState.Open)]
    [InlineData(FiscalPeriodState.Closed, FiscalPeriodState.Open)]
    [InlineData(FiscalPeriodState.Closed, FiscalPeriodState.Closing)]
    public void Reopening_and_state_skips_are_not_part_of_the_close(FiscalPeriodState from, FiscalPeriodState to)
    {
        Assert.False(FiscalPeriod.CanAdvance(from, to));
    }

    [Theory]
    [InlineData(FiscalPeriodState.Locked)]
    [InlineData(FiscalPeriodState.Closed)]
    public void A_locked_or_closed_period_can_be_reopened(FiscalPeriodState from)
    {
        Assert.True(FiscalPeriod.CanReopen(from, FiscalPeriodState.Open));
    }

    [Theory]
    [InlineData(FiscalPeriodState.Open)]
    [InlineData(FiscalPeriodState.Closing)]
    public void An_open_or_closing_period_is_not_reopened(FiscalPeriodState from)
    {
        Assert.False(FiscalPeriod.CanReopen(from, FiscalPeriodState.Open));
    }

    [Fact]
    public void Only_an_open_or_closing_period_accepts_a_posting()
    {
        Assert.True(new FiscalPeriod { State = FiscalPeriodState.Open }.IsOpenForPosting);
        Assert.True(new FiscalPeriod { State = FiscalPeriodState.Closing }.IsOpenForPosting);
        Assert.False(new FiscalPeriod { State = FiscalPeriodState.Locked }.IsOpenForPosting);
        Assert.False(new FiscalPeriod { State = FiscalPeriodState.Closed }.IsOpenForPosting);
    }

    [Fact]
    public void Closing_the_period_stamps_the_close_and_reopening_clears_it()
    {
        var period = new FiscalPeriod { State = FiscalPeriodState.Locked };
        var now = DateTimeOffset.UnixEpoch;
        var userId = Guid.NewGuid();

        period.MoveTo(FiscalPeriodState.Closed, now, userId);

        Assert.Equal(FiscalPeriodState.Closed, period.State);
        Assert.Equal(now, period.ClosedAtUtc);
        Assert.Equal(userId, period.ClosedByUserId);

        period.MoveTo(FiscalPeriodState.Open, now, userId);

        Assert.Equal(FiscalPeriodState.Open, period.State);
        Assert.Null(period.ClosedAtUtc);
        Assert.Null(period.ClosedByUserId);
    }
}
