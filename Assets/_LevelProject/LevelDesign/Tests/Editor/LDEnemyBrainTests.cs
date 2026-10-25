using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class LDEnemyBrainTests
{
    private static readonly Vector3 Player = Vector3.zero;

    // A candidate north of the player at the given distance, its cover between it and the player.
    private static LDCoverCandidate North(float distance, bool visible = false, bool occupied = false)
        => new LDCoverCandidate(new Vector3(0, 0, distance), Vector3.back, visible, occupied);

    private static LDCoverCandidate East(float distance)
        => new LDCoverCandidate(new Vector3(distance, 0, 0), Vector3.left, false, false);

    [Test] public void GorunenNoktaSecilmez()
        => Assert.AreEqual(1, LDEnemyBrain.ChooseCover(new List<LDCoverCandidate> { North(10, visible: true), North(14) }, new Vector3(0, 0, 20), Player, null));

    [Test] public void OyuncuyaSirtiDonukNoktaSecilmez()
    {
        var wrongWay = new LDCoverCandidate(new Vector3(0, 0, 10), Vector3.forward, false, false);
        Assert.AreEqual(1, LDEnemyBrain.ChooseCover(new List<LDCoverCandidate> { wrongWay, North(14) }, new Vector3(0, 0, 20), Player, null));
    }

    [Test] public void DoluNoktaSecilmez()
        => Assert.AreEqual(1, LDEnemyBrain.ChooseCover(new List<LDCoverCandidate> { North(10, occupied: true), North(14) }, new Vector3(0, 0, 20), Player, null));

    [Test] public void IdealMesafeTercihEdilir()
        => Assert.AreEqual(1, LDEnemyBrain.ChooseCover(new List<LDCoverCandidate> { North(3.5f), North(LDEnemyBrain.IdealRange), North(18) }, new Vector3(0, 0, 20), Player, null));

    [Test] public void OyuncuyaCokYakinNoktaSecilmez()
        => Assert.AreEqual(-1, LDEnemyBrain.ChooseCover(new List<LDCoverCandidate> { North(2f) }, new Vector3(0, 0, 20), Player, null));

    [Test] public void UygunNoktaYoksaEksiBir()
        => Assert.AreEqual(-1, LDEnemyBrain.ChooseCover(new List<LDCoverCandidate>(), new Vector3(0, 0, 20), Player, null));

    [Test] public void Kusatici_ArkadasindanFarkliAciyiSecer()
    {
        // The ally holds the north; the flanker should take the east point even though both are equally good otherwise.
        var candidates = new List<LDCoverCandidate> { North(10), East(10) };
        Assert.AreEqual(1, LDEnemyBrain.ChooseCover(candidates, new Vector3(10, 0, 10), Player, new Vector3(0, 0, 9)));
    }

    [Test] public void AciEtrafinda()
        => Assert.AreEqual(90f, LDEnemyBrain.AngleAround(Player, new Vector3(0, 0, 5), new Vector3(7, 0, 0)), 0.01f);

    [Test] public void Siper_AcigaCikincaYerDegistirir()
    {
        Assert.IsTrue(LDEnemyBrain.ShouldRelocate(coverVisible: true, secondsInCover: 0.5f));
        Assert.IsFalse(LDEnemyBrain.ShouldRelocate(coverVisible: false, secondsInCover: 3f));
        Assert.IsTrue(LDEnemyBrain.ShouldRelocate(coverVisible: false, secondsInCover: LDEnemyBrain.MaxCoverTime + 0.1f));
    }
}
