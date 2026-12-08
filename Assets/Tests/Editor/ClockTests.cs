using NUnit.Framework;
using UnityEngine;

// 보스 = 다음 시각의 관문: 보스 방 X:59, 처치하면 정각 (WorldLevelStructure 5절)
public class ClockTests
{
    [Test]
    public void BossRoomHoldsClockAtFiftyNine()
    {
        var go = new GameObject("ClockTestFlow");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            Assert.AreEqual("18:00", flow.TimeText);

            // 관문 결전 = 시계 X:59
            flow.Run.clockHeld = true;
            Assert.AreEqual("18:59", flow.TimeText);
            Assert.AreEqual(18f + 59f / 60f, flow.DialHour, 1e-4f);

            // 처치하면 정각
            flow.Run.clockHeld = false;
            flow.Run.elapsedHours = 1;
            Assert.AreEqual("19:00", flow.TimeText);

            flow.Run.clockHeld = true;
            Assert.AreEqual("19:59", flow.TimeText);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void SlowResumesOnlyAfterAllStopsAreReleased()
    {
        var victory = new object();
        var pause = new object();
        var rewind = new object();
        try
        {
            TimeControl.Slow(victory, 0.35f);
            Assert.AreEqual(0.35f, Time.timeScale);
            TimeControl.Stop(pause);
            TimeControl.Stop(rewind);
            TimeControl.Release(rewind);
            Assert.AreEqual(0f, Time.timeScale);
            TimeControl.Release(pause);
            Assert.AreEqual(0.35f, Time.timeScale);

            TimeControl.Stop(pause);
            TimeControl.Release(victory);
            Assert.AreEqual(0f, Time.timeScale);
            TimeControl.Release(pause);
            Assert.AreEqual(1f, Time.timeScale);
        }
        finally
        {
            TimeControl.Release(victory);
            TimeControl.Release(pause);
            TimeControl.Release(rewind);
        }
    }
}
