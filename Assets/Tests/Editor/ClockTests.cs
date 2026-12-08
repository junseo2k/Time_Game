using System.Reflection;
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
            var enter = typeof(GameFlow).GetMethod("EnterStage", BindingFlags.Instance | BindingFlags.NonPublic);

            enter.Invoke(flow, new object[] { 2 });
            Assert.AreEqual("18:00", flow.TimeText);

            enter.Invoke(flow, new object[] { 3 });
            Assert.AreEqual("18:59", flow.TimeText);
            Assert.AreEqual(18f + 59f / 60f, flow.DialHour, 1e-4f);

            // 처치 = ClearStage의 시계 부분
            flow.Run.clockHeld = false;
            flow.Run.elapsedHours = 1;
            Assert.AreEqual("19:00", flow.TimeText);

            enter.Invoke(flow, new object[] { 6 });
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

    [Test]
    public void ClearStageIgnoresCallsWhileBossVictoryIsPending()
    {
        var go = new GameObject("BossVictoryFlow");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var state = typeof(GameFlow).GetProperty(nameof(GameFlow.State));
            state.GetSetMethod(true).Invoke(flow, new object[] { GameState.BossVictory });
            flow.Run.elapsedHours = 1;
            flow.ClearStage();
            Assert.AreEqual(GameState.BossVictory, flow.State);
            Assert.AreEqual(1, flow.Run.elapsedHours);
            Assert.AreEqual(0, flow.Run.gold);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void FirstBossWaitsForDialogueAndPresentation(bool dialogueFirst)
    {
        var go = new GameObject("FirstBossIntroTest");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            System.Action finishDialogue = null;
            flow.ChapterSceneRequested += (scene, complete) =>
            {
                Assert.AreEqual(ChapterScene.FirstBossIntro, scene);
                finishDialogue = complete;
            };
            flow.BossIntroPresentationRequested += () => { };
            var start = typeof(GameFlow).GetMethod("StartCombatStage",
                BindingFlags.Instance | BindingFlags.NonPublic);

            start.Invoke(flow, new object[] { 3 });
            Assert.AreEqual(GameState.BossIntro, flow.State);
            Assert.AreEqual("18:59", flow.TimeText);
            if (dialogueFirst) finishDialogue();
            else flow.CompleteBossIntroPresentation();
            Assert.AreEqual(GameState.BossIntro, flow.State);
            if (dialogueFirst) flow.CompleteBossIntroPresentation();
            else finishDialogue();
            Assert.AreEqual(GameState.Playing, flow.State);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
