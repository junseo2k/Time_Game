using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class BranchingBossTests
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;

    [Test]
    public void TerrainOverlapAndRewindPreserveEarlierPatches()
    {
        var go = new GameObject("TerrainHistoryTest");
        try
        {
            var boss = go.AddComponent<BranchingBoss>();
            boss.BaseTerrain = RoomLayouts.BranchingArena;
            var patchType = typeof(BranchingBoss).GetNestedType("Patch", BindingFlags.NonPublic);
            var patches = (System.Collections.IList)typeof(BranchingBoss).GetField("patches", Instance).GetValue(boss);
            object Patch(Vector2 center)
            {
                object patch = System.Activator.CreateInstance(patchType);
                patchType.GetField("center").SetValue(patch, center);
                patchType.GetField("size").SetValue(patch, new Vector2(4f, 4f));
                patchType.GetField("remaining").SetValue(patch, 10f);
                return patch;
            }
            var terrainAt = typeof(BranchingBoss).GetMethod("TerrainAt", Instance);
            int Terrain(Vector2 point) => (int)terrainAt.Invoke(boss, new object[] { point });
            Assert.AreEqual(1, Terrain(new Vector2(-7.5f, 0f)));
            Assert.AreEqual(0, Terrain(Vector2.zero));
            Assert.AreEqual(2, Terrain(new Vector2(7.5f, 0f)));
            var balance = CombatBalance.Instance.branchingBoss;
            Assert.AreEqual(0.7f, balance.waterMoveMultiplier);
            Assert.AreEqual(balance.waterMoveMultiplier, boss.MovementMultiplier(new Vector2(-7.5f, 0f)));
            Assert.AreEqual(1f, boss.MovementMultiplier(Vector2.zero));

            // 일반 → 물 → 마른 지형. 마른 지형은 유지된다.
            patches.Add(Patch(new Vector2(-7.5f, 0f)));
            Assert.AreEqual(2, Terrain(new Vector2(-7.5f, 0f)), "Water flips to dry");
            patches.Add(Patch(new Vector2(7.5f, 0f)));
            Assert.AreEqual(2, Terrain(new Vector2(7.5f, 0f)), "Dry stays dry");
            patches.Clear();

            patches.Add(Patch(Vector2.zero));
            Assert.AreEqual(1, Terrain(Vector2.zero), "Plain floor becomes water");
            object snapshot = boss.Capture();
            patches.Add(Patch(Vector2.zero));
            Assert.AreEqual(2, Terrain(Vector2.zero), "Striking the new water flips it to dry");
            Assert.AreEqual(balance.dryMoveMultiplier, boss.MovementMultiplier(Vector2.zero));
            patches.RemoveAt(1);
            Assert.AreEqual(1, Terrain(Vector2.zero), "Underlying water remains");
            Assert.AreEqual(balance.waterMoveMultiplier, boss.MovementMultiplier(Vector2.zero));
            patches.Clear();
            Assert.AreEqual(0, Terrain(Vector2.zero), "Base terrain returns after the final patch expires");
            Assert.AreEqual(1f, boss.MovementMultiplier(Vector2.zero));
            boss.Restore(snapshot);
            Assert.AreEqual(1, patches.Count);
            Assert.AreEqual(1, Terrain(Vector2.zero), "Rewind restores the patch list");
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void SprayHitsInEveryDirectionWithinSixArtPixels()
    {
        var inSpray = typeof(BranchingBoss).GetMethod("InSpray", Static);
        var origin = new Vector2(2f, 1f);
        float radius = (float)typeof(BranchingBoss).GetProperty("SprayRadius", Static).GetValue(null);
        Assert.AreEqual(6f / 32f, radius);
        bool Hit(Vector2 offset) => (bool)inSpray.Invoke(null, new object[] { origin + offset, origin, radius });

        foreach (Vector2 direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
        {
            Assert.IsTrue(Hit(direction * (6f / 32f)));
            Assert.IsFalse(Hit(direction * (7f / 32f)));
        }
    }

    [Test]
    public void RewindBeforeBranchChoiceReplaysTheSameChoices()
    {
        var go = new GameObject("BranchTest");
        try
        {
            var boss = go.AddComponent<BranchingBoss>();
            object snapshot = boss.Capture();
            snapshot.GetType().GetField("randomState").SetValue(snapshot, 12345u);
            boss.Restore(snapshot);
            var draw = typeof(BranchingBoss).GetMethod("DrawBranch", Instance);
            var original = new int[32];
            for (int i = 0; i < original.Length; i++)
                original[i] = (int)draw.Invoke(boss, null);

            CollectionAssert.Contains(original, 0);
            CollectionAssert.Contains(original, 1);
            var previousRandom = Random.state;
            for (int i = 0; i < 8; i++) _ = Random.value;
            Random.state = previousRandom;
            boss.Restore(snapshot);
            for (int i = 0; i < original.Length; i++)
                Assert.AreEqual(original[i], draw.Invoke(boss, null));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void RotatedChannelUsesItsVisibleFootprint()
    {
        var inBox = typeof(BranchingBoss).GetMethod("InBox", Static);
        var center = new Vector2(2f, 1f);
        var size = new Vector2(7f, 1.25f);
        bool InChannel(Vector2 point) => (bool)inBox.Invoke(null, new object[] { point, center, size, 90f });

        Assert.IsTrue(InChannel(center + Vector2.up * 3f));
        Assert.IsFalse(InChannel(center + Vector2.right));
    }
}
