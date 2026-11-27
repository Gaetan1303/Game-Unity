using NUnit.Framework;

public class ArteIntentTests
{
    [Test]
    public void Linear_AlwaysKeepsTheHeldDirection()
    {
        Assert.AreEqual(ArteDir.Up, ArteIntent.Resolve(ArteDir.Up, 0f, BattleMovement.Linear));
        Assert.AreEqual(ArteDir.Forward, ArteIntent.Resolve(ArteDir.Forward, 99f, BattleMovement.Linear));
        Assert.AreEqual(ArteDir.Neutral, ArteIntent.Resolve(ArteDir.Neutral, 99f, BattleMovement.Linear));
    }

    [Test]
    public void Free_AcceptsAFreshFlick()
    {
        Assert.AreEqual(ArteDir.Up, ArteIntent.Resolve(ArteDir.Up, 0.05f, BattleMovement.Free));
        Assert.AreEqual(ArteDir.Down, ArteIntent.Resolve(ArteDir.Down, ArteIntent.FlickWindow, BattleMovement.Free));
        Assert.AreEqual(ArteDir.Forward, ArteIntent.Resolve(ArteDir.Forward, 0f, BattleMovement.Free));
    }

    [Test]
    public void Free_TreatsAHeldDirectionAsWalking()
    {
        // on marche vers le haut depuis un moment : J seul doit rester une attaque normale
        Assert.AreEqual(ArteDir.Neutral, ArteIntent.Resolve(ArteDir.Up, 1f, BattleMovement.Free));
        Assert.AreEqual(ArteDir.Neutral, ArteIntent.Resolve(ArteDir.Forward, ArteIntent.FlickWindow + 0.01f, BattleMovement.Free));
        Assert.AreEqual(ArteDir.Neutral, ArteIntent.Resolve(ArteDir.Neutral, 0f, BattleMovement.Free));
    }
}
