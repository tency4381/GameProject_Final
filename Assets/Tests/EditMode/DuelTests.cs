using NUnit.Framework;
using ParryHero;

public sealed class DuelTests
{
    Duel duel;

    [SetUp]
    public void StartDuel()
    {
        duel = new Duel(new DuelRules());
        duel.Start();
    }

    [TestCase(-120001, Grade.Miss)]
    [TestCase(-120000, Grade.Good)]
    [TestCase(-41000, Grade.Good)]
    [TestCase(-40000, Grade.Perfect)]
    [TestCase(0, Grade.Perfect)]
    [TestCase(40000, Grade.Perfect)]
    [TestCase(40001, Grade.Good)]
    [TestCase(41000, Grade.Good)]
    [TestCase(120000, Grade.Good)]
    [TestCase(120001, Grade.Miss)]
    public void InclusiveTimingWindows(int offsetUs, Grade expected)
    {
        duel.Press(1000000L + offsetUs);
        Assert.That(duel.Last.Value.Grade, Is.EqualTo(expected));
        Assert.That(duel.Health, Is.EqualTo(expected == Grade.Miss ? 4 : 5));
    }

    [TestCase(-60000, 12)]
    [TestCase(60000, 12)]
    [TestCase(60001, 11.9999)]
    [TestCase(0, 18)]
    [TestCase(120000, 6)]
    public void RewardsUseAbsoluteUnroundedError(int offsetUs, double reward)
    {
        duel.Press(1000000L + offsetUs);
        Assert.That(duel.Balance, Is.EqualTo(80 - reward).Within(.000001));
    }

    [Test]
    public void RestAndConsumedWindowDoNotBufferInputs()
    {
        duel.Press(1000000);
        duel.Press(1001000);
        duel.Press(3999999);
        Assert.That(duel.Balance, Is.EqualTo(62));
        Assert.That(duel.Health, Is.EqualTo(5));
        duel.Press(4000000);
        Assert.That(duel.Health, Is.EqualTo(4));
        duel.Press(5120000);
        Assert.That(duel.Health, Is.EqualTo(4));
        duel.Press(5350000);
        duel.Press(5700000);
        Assert.That(duel.FlurryResult(0).Value.Grade, Is.EqualTo(Grade.Miss));
        Assert.That(duel.FlurryResult(1).Value.Reward, Is.EqualTo(6));
        Assert.That(duel.FlurryResult(2).Value.Reward, Is.EqualTo(6));
        Assert.That(duel.Balance, Is.EqualTo(50));
    }

    [TestCase(0, 18400000)]
    [TestCase(60000, 27160000)]
    [TestCase(120000, 57320000)]
    public void FullFightMatchesTheDesign(int offsetUs, long expectedEnd)
    {
        for (long cycle = 0; duel.State == DuelState.Fighting && cycle < 30; cycle++)
        {
            foreach (long target in new long[] { 1000000, 5000000, 5350000, 5700000 })
                duel.Press(cycle * 8700000 + target + offsetUs);
        }
        Assert.That(duel.State, Is.EqualTo(DuelState.Won));
        Assert.That(duel.ElapsedUs, Is.EqualTo(expectedEnd));
        Assert.That(duel.Balance, Is.Zero);
        Assert.That(duel.Health, Is.EqualTo(5));
        Assert.That(duel.MeanErrorMs, Is.EqualTo(offsetUs / 1000.0));
    }

    [Test]
    public void MissesExpireOnlyAfterDeadlineAndAFrameStallCatchesUp()
    {
        duel.Advance(1120000);
        Assert.That(duel.Health, Is.EqualTo(5));
        duel.Advance(60000000);
        Assert.That(duel.State, Is.EqualTo(DuelState.Lost));
        Assert.That(duel.ElapsedUs, Is.EqualTo(9820000));
        Assert.That(duel.HeavyMisses, Is.EqualTo(2));
        Assert.That(duel.FlurryMisses, Is.EqualTo(3));
        duel.Start();
        Assert.That(duel.ElapsedUs, Is.Zero);
        Assert.That(duel.Health, Is.EqualTo(5));
        Assert.That(duel.Balance, Is.EqualTo(80));
        Assert.That(duel.Last, Is.Null);
        Assert.That(duel.FlurryResult(0), Is.Null);
    }
}
