using System.Globalization;
using XpTracker.Core;

namespace XpTracker.Core.Tests;

public class XpDisplayTextTests
{
    [Fact]
    public void LiveGame_ShowsXpTimeAndBothOutcomes()
    {
        var clock = Started("10:00:00");

        var lines = XpDisplayText.For(clock, GameMode.Ranked, At("10:06:12"));

        Assert.Equal(new[] { "XP time:|6:12|", "If win:|+49|xp", "If loss:|+35|xp" }, Rows(lines));
    }

    [Fact]
    public void LiveGame_BelowTheMinimumXpTime_ShowsZero()
    {
        var clock = Started("10:00:00");

        var lines = XpDisplayText.For(clock, GameMode.Ranked, At("10:00:59"));

        Assert.Equal(new[] { "XP time:|0:59|", "If win:|+0|xp", "If loss:|+0|xp" }, Rows(lines));
    }

    [Fact]
    public void LiveGame_AfterAnAfkTurn_ShowsPaused()
    {
        var clock = Started("10:00:00");
        clock.MarkCurrentTurnAfk();
        clock.StartTurn(Side.Opponent, At("10:00:55"));

        var lines = XpDisplayText.For(clock, GameMode.Ranked, At("10:01:00"));

        Assert.Equal("XP time:|0:00 (paused)|", Rows(lines)[0]);
    }

    [Fact]
    public void FinishedGame_ShowsSummaryWithMulliganAndEarnedXp()
    {
        var clock = new XpClock();
        clock.StartMulligan(At("09:59:20"));
        clock.StartTurn(Side.Player, At("10:00:00"));
        clock.EndGame(At("10:17:17"), GameResult.Win);

        var lines = XpDisplayText.For(clock, GameMode.TavernBrawl, At("10:20:00"));

        Assert.Equal(new[] { "Last game:|Win|", "XP time:|17:17|", "Total time:|17:57|", "Earned:|+97|xp" }, Rows(lines));
    }

    [Fact]
    public void FinishedTie_EarnsTheLossXp()
    {
        var clock = Started("10:00:00");
        clock.EndGame(At("10:05:00"), GameResult.Tie);

        // 300 s × 0.093215 = 27.96 → 28
        Assert.Equal("Earned:|+28|xp", Rows(XpDisplayText.For(clock, GameMode.Ranked, At("10:06:00")))[3]);
    }

    [Fact]
    public void LongGame_ShowsTheCap()
    {
        var clock = Started("10:00:00");

        var lines = XpDisplayText.For(clock, GameMode.Ranked, At("10:35:00"));

        Assert.Equal(new[] { "XP time:|30:00 (max)|", "If win:|+235|xp", "If loss:|+168|xp" }, Rows(lines));
    }

    [Fact]
    public void Damage_AreTheLastRows_LiveAndAfterTheGame()
    {
        var clock = Started("10:00:00");

        Assert.Equal(
            new[] { "XP time:|6:12|", "If win:|+49|xp", "If loss:|+35|xp", "Event XP:|+6|", "Total Damage:|47|", "Hero Damage:|21|" },
            Rows(XpDisplayText.For(clock, GameMode.Ranked, At("10:06:12"), eventActive: true, damageDealt: 47, heroDamageDealt: 21)));

        clock.EndGame(At("10:06:12"), GameResult.Win);
        var summary = Rows(XpDisplayText.For(clock, GameMode.Ranked, At("10:07:00"), damageDealt: 47, heroDamageDealt: 21));
        Assert.Equal(new[] { "Total Damage:|47|", "Hero Damage:|21|" }, summary.Skip(summary.Length - 2));
    }

    [Fact]
    public void Damage_SwitchedOff_ShowsNoDamageRows()
    {
        var lines = XpDisplayText.For(Started("10:00:00"), GameMode.Ranked, At("10:06:12"), damageDealt: null, heroDamageDealt: null);

        Assert.DoesNotContain(lines, l => l.Label.Contains("Damage"));
    }

    [Fact]
    public void UnmeasuredMode_ShowsNothing()
    {
        Assert.Empty(XpDisplayText.For(Started("10:00:00"), GameMode.Other, At("10:05:00")));
    }

    [Fact]
    public void BeforeTheFirstTurn_ShowsNothing()
    {
        var clock = new XpClock();
        clock.StartMulligan(At("10:00:00"));

        Assert.Empty(XpDisplayText.For(clock, GameMode.Ranked, At("10:00:30")));
        Assert.Empty(XpDisplayText.For(null, GameMode.Ranked, At("10:00:30")));
    }

    private static string[] Rows(IReadOnlyList<XpLine> lines) =>
        lines.Select(l => l.Label + "|" + l.Value + "|" + (l.IsXp ? "xp" : string.Empty)).ToArray();

    private static XpClock Started(string time)
    {
        var clock = new XpClock();
        clock.StartTurn(Side.Player, At(time));
        return clock;
    }

    private static DateTime At(string time) =>
        DateTime.ParseExact("2026-11-08 " + time, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
