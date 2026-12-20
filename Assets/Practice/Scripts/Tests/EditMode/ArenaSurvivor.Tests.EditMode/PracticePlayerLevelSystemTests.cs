using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PracticePlayerLevelSystemTests
{
    // Thin test subclass to configure protected fields and trigger Awake/OnEnable in EditMode.
    private sealed class TestablePlayerLevelSystem : PracticePlayerLevelSystem
    {
        public void InitializeForEditMode(int startLevel, float firstLevelXp, float xpStep)
        {
            startingLevel = startLevel;
            startingExperienceRequired = firstLevelXp;
            experienceMultiplier = xpStep;
            Awake();
            OnEnable();
        }

        public void TeardownForEditMode()
        {
            OnDisable();
        }
    }

    private GameObject playerObject;
    private PracticePlayerExperience playerExperience;
    private TestablePlayerLevelSystem levelSystem;

    [SetUp]
    public void SetUp()
    {
        playerObject = new GameObject("TestPlayer_LevelSystem");
        playerExperience = playerObject.AddComponent<PracticePlayerExperience>();
        levelSystem = playerObject.AddComponent<TestablePlayerLevelSystem>();
        levelSystem.InitializeForEditMode(startLevel: 1, firstLevelXp: 10f, xpStep: 5f);
    }

    [TearDown]
    public void TearDown()
    {
        if (levelSystem != null)
        {
            levelSystem.TeardownForEditMode();
            levelSystem = null;
        }

        if (playerObject != null)
        {
            Object.DestroyImmediate(playerObject);
            playerObject = null;
        }
    }

    [Test]
    public void AddExperience_ExactThreshold_LevelsUpWithZeroRemainder()
    {
        float reportedLevel = 0f;
        levelSystem.LevelChanged += newLevel => reportedLevel = newLevel;

        // Default progression: Lv1 requires 10 XP, +5 XP per level -> Lv2 requires 15 XP.
        playerExperience.AddExperience(10f);

        Assert.AreEqual(2f, levelSystem.CurrentLevel);
        Assert.AreEqual(0f, levelSystem.CurrentExperience, 0.001f);
        Assert.AreEqual(15f, levelSystem.ExperienceToNextLevel, 0.001f);
        Assert.AreEqual(2f, reportedLevel);
    }

    [Test]
    public void AddExperience_MultiLevelUp_CarriesOverExcessXpAndFiresEvents()
    {
        List<float> leveledUpSequence = new List<float>();
        float lastReportedXp = -1f;
        float lastReportedRequired = -1f;

        levelSystem.LevelChanged += level => leveledUpSequence.Add(level);
        levelSystem.ExperienceChanged += (xp, req) =>
        {
            lastReportedXp = xp;
            lastReportedRequired = req;
        };

        // Lv1->Lv2 needs 10, Lv2->Lv3 needs 15 (25 total), leaving 2 XP toward Lv3 (20 required).
        playerExperience.AddExperience(27f);

        Assert.AreEqual(3f, levelSystem.CurrentLevel);
        Assert.AreEqual(2f, levelSystem.CurrentExperience, 0.001f);
        Assert.AreEqual(20f, levelSystem.ExperienceToNextLevel, 0.001f);
        CollectionAssert.AreEqual(new[] { 2f, 3f }, leveledUpSequence);
        Assert.AreEqual(2f, lastReportedXp, 0.001f);
        Assert.AreEqual(20f, lastReportedRequired, 0.001f);
    }

    [Test]
    public void AddExperience_NonPositiveAmount_IsIgnored()
    {
        bool eventFired = false;
        levelSystem.LevelChanged += _ => eventFired = true;
        levelSystem.ExperienceChanged += (_, __) => eventFired = true;

        playerExperience.AddExperience(0f);
        playerExperience.AddExperience(-25f);

        Assert.AreEqual(1f, levelSystem.CurrentLevel);
        Assert.AreEqual(0f, levelSystem.CurrentExperience, 0.001f);
        Assert.IsFalse(eventFired);
    }
}
