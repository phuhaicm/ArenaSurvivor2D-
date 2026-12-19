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
        // Trong EditMode, Unity không tự gọi Awake/OnEnable trên MonoBehaviour thường -> khởi tạo thủ công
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

        // Xóa phần tử đầu (A) -> phần tử cuối (C) phải được swap lên vị trí 0 và cập nhật index trong Dictionary
        PracticeTargetRegistry.UnregisterTarget(enemyA);
        Assert.AreEqual(2, PracticeTargetRegistry.Count);

        // Xóa tiếp phần tử vừa được swap (C) để chứng minh Dictionary đã trỏ đúng index mới của C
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

        // Phá hủy enemyA trong EditMode (không chạy OnDisable) -> để lại reference bị Destroy ở index 0
        Object.DestroyImmediate(enemyA.gameObject);

        // UnregisterAt(0) phải dọn sạch reference đã Destroy (nhờ ReferenceEquals) mà không văng lỗi
        PracticeTargetRegistry.UnregisterAt(0);

        Assert.AreEqual(1, PracticeTargetRegistry.Count);
        Assert.AreSame(enemyB, PracticeTargetRegistry.ActiveTargets[0]);
    }
}
