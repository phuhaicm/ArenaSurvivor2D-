using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PracticeTargetRegistryTests
{
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    [SetUp]
    public void SetUp()
    {
        PracticeTargetRegistry.ClearAll();
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            if (spawnedObjects[i] != null)
            {
                Object.DestroyImmediate(spawnedObjects[i]);
            }
        }

        spawnedObjects.Clear();
        PracticeTargetRegistry.ClearAll();
    }

    private PracticeEnemyHealth CreateAndRegisterTestEnemy(string objectName)
    {
        GameObject go = new GameObject(objectName);
        spawnedObjects.Add(go);

        PracticeEnemyHealth enemy = go.AddComponent<PracticeEnemyHealth>();
        // EditMode does not auto-invoke Awake/OnEnable on regular MonoBehaviours, so initialize manually.
        enemy.ConfigureMaxHealthAndRefill(100f);
        PracticeTargetRegistry.RegisterTarget(enemy);
        return enemy;
    }

    [Test]
    public void RegisterTarget_IgnoresDuplicateRegistration()
    {
        PracticeEnemyHealth enemy = CreateAndRegisterTestEnemy("Enemy_DuplicateTest");

        PracticeTargetRegistry.RegisterTarget(enemy);
        PracticeTargetRegistry.RegisterTarget(enemy);

        Assert.AreEqual(1, PracticeTargetRegistry.Count);
        Assert.AreSame(enemy, PracticeTargetRegistry.ActiveTargets[0]);
    }

    [Test]
    public void UnregisterTarget_SwapAndPop_UpdatesRemainingTargetIndicesCorrectly()
    {
        PracticeEnemyHealth enemyA = CreateAndRegisterTestEnemy("Enemy_A");
        PracticeEnemyHealth enemyB = CreateAndRegisterTestEnemy("Enemy_B");
        PracticeEnemyHealth enemyC = CreateAndRegisterTestEnemy("Enemy_C");

        Assert.AreEqual(3, PracticeTargetRegistry.Count);

        // Removing the first element (A) swaps the last element (C) into index 0 and updates the index dictionary.
        PracticeTargetRegistry.UnregisterTarget(enemyA);
        Assert.AreEqual(2, PracticeTargetRegistry.Count);

        // Removing the swapped element (C) confirms the dictionary tracks its new index.
        PracticeTargetRegistry.UnregisterTarget(enemyC);
        Assert.AreEqual(1, PracticeTargetRegistry.Count);
        Assert.AreSame(enemyB, PracticeTargetRegistry.ActiveTargets[0]);
    }

    [Test]
    public void UnregisterAt_RemovesDestroyedEnemyCleanlyWithoutError()
    {
        PracticeEnemyHealth enemyA = CreateAndRegisterTestEnemy("Enemy_Destroyed");
        PracticeEnemyHealth enemyB = CreateAndRegisterTestEnemy("Enemy_Alive");

        Assert.AreEqual(2, PracticeTargetRegistry.Count);

        // Destroying enemyA in EditMode skips OnDisable, leaving a destroyed reference at index 0.
        Object.DestroyImmediate(enemyA.gameObject);

        // UnregisterAt(0) must prune the destroyed reference cleanly via ReferenceEquals without throwing.
        PracticeTargetRegistry.UnregisterAt(0);

        Assert.AreEqual(1, PracticeTargetRegistry.Count);
        Assert.AreSame(enemyB, PracticeTargetRegistry.ActiveTargets[0]);
    }
}
