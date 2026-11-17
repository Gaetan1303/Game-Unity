using System.Collections.Generic;
using NUnit.Framework;

/// <summary>AnimPlayer / AnimData n'ont aucune dépendance Unity : testables sans scène.</summary>
public class AnimPlayerTests
{
    static AnimClip Clip(string name, bool loop, params AnimFrame[] frames)
    {
        return new AnimClip { name = name, loop = loop, frames = frames };
    }

    static AnimSet MakeSet()
    {
        return new AnimSet
        {
            actor = "test", folder = "t", facesRight = true,
            clips = new[]
            {
                Clip("idle", true,  new AnimFrame { s = "a", t = 0.5f }, new AnimFrame { s = "b", t = 0.5f }),
                Clip("atk",  false, new AnimFrame { s = "a", t = 0.1f }, new AnimFrame { s = "b", t = 0.1f, ev = "hit" }, new AnimFrame { s = "c", t = 0.1f }),
                Clip("multi", false, new AnimFrame { s = "a", t = 0.1f, ev = "e0" }, new AnimFrame { s = "b", t = 0.1f, ev = "e1" }, new AnimFrame { s = "c", t = 0.1f, ev = "e2" }),
            }
        };
    }

    static AnimPlayer MakePlayer(List<string> events)
    {
        var p = new AnimPlayer { Set = MakeSet() };
        if (events != null) p.Event += e => events.Add(e);
        return p;
    }

    [Test]
    public void Play_UnknownClip_ReturnsFalse()
    {
        Assert.IsFalse(MakePlayer(null).Play("nope"));
    }

    [Test]
    public void LengthAndTimeOf_AreComputedFromFrames()
    {
        var p = MakePlayer(null);
        Assert.AreEqual(0.3f, p.LengthOf("atk"), 1e-5f);
        Assert.AreEqual(0.1f, p.TimeOf("atk", "hit"), 1e-5f);
        Assert.AreEqual(-1f, p.TimeOf("atk", "absent"));
    }

    [Test]
    public void Event_FiresWhenEnteringItsFrame()
    {
        var ev = new List<string>();
        var p = MakePlayer(ev);
        p.Play("atk");
        p.Update(0.05f);
        Assert.IsEmpty(ev);
        p.Update(0.06f);                         // t = 0.11 -> frame 1
        CollectionAssert.AreEqual(new[] { "hit" }, ev);
    }

    [Test]
    public void Speed_ScalesClipTime()
    {
        var ev = new List<string>();
        var p = MakePlayer(ev);
        p.Play("atk", 2f);
        p.Update(0.06f);                         // 0.06 * 2 = 0.12 -> frame 1
        CollectionAssert.AreEqual(new[] { "hit" }, ev);
    }

    [Test]
    public void LargeStep_FiresEveryEventInOrder()
    {
        var ev = new List<string>();
        var p = MakePlayer(ev);
        p.Play("multi");                         // e0 à l'entrée du clip
        p.Update(1f);
        CollectionAssert.AreEqual(new[] { "e0", "e1", "e2" }, ev);
        Assert.IsTrue(p.Finished);
    }

    [Test]
    public void NonLoopingClip_FinishesAndHoldsLastFrame()
    {
        var p = MakePlayer(null);
        p.Play("atk");
        p.Update(5f);
        Assert.IsTrue(p.Finished);
        Assert.AreEqual(p.LengthOf("atk"), p.Time, 1e-5f);
        Assert.AreEqual("c", p.Pose.sprite);
    }

    [Test]
    public void LoopingClip_WrapsAround()
    {
        var p = MakePlayer(null);
        p.Play("idle");
        p.Update(1.2f);                          // 1,2 s = 1 tour (1,0) + 0,2 s -> premier frame
        Assert.IsFalse(p.Finished);
        Assert.AreEqual("a", p.Pose.sprite);
    }

    [Test]
    public void Play_SameClipWithoutRestart_DoesNotRewind()
    {
        var p = MakePlayer(null);
        p.Play("idle");
        p.Update(0.3f);
        float t = p.Time;
        p.Play("idle");
        Assert.AreEqual(t, p.Time, 1e-6f);
        p.Play("idle", 1f, true);
        Assert.AreEqual(0f, p.Time, 1e-6f);
    }

    [Test]
    public void Tint_IsParsedOnce_AndInvalidValuesMeanNoTint()
    {
        float r, g, b;
        new AnimFrame { tint = "#FF8000" }.GetTint(out r, out g, out b);
        Assert.AreEqual(1f, r, 1e-3f);
        Assert.AreEqual(128f / 255f, g, 1e-3f);
        Assert.AreEqual(0f, b, 1e-3f);

        new AnimFrame { tint = "rouge" }.GetTint(out r, out g, out b);
        Assert.AreEqual(new[] { 1f, 1f, 1f }, new[] { r, g, b });

        new AnimFrame { tint = "#GG0000" }.GetTint(out r, out g, out b);
        Assert.AreEqual(new[] { 1f, 1f, 1f }, new[] { r, g, b });

        new AnimFrame { tint = null }.GetTint(out r, out g, out b);
        Assert.AreEqual(new[] { 1f, 1f, 1f }, new[] { r, g, b });
    }
}
