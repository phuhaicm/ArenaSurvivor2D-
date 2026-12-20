#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class PracticeContentValidator
{
    private static readonly Regex SnakeCaseRegex =
        new Regex("^[a-z0-9]+(_[a-z0-9]+)*$");

    [MenuItem("Tools/Practice/Validate All Content Data")]
    public static void ValidateAllContentData()
    {
        int errorCount = 0;
        int warningCount = 0;

        errorCount += ValidateBossAttackDefinitions(ref warningCount);
        errorCount += ValidateBossPhaseDefinitions(ref warningCount);
        errorCount += ValidateGenericScriptableObjects(
            "PracticeUpgradeDefinition",
            ref warningCount
        );
        errorCount += ValidateGenericScriptableObjects(
            "PracticeEnemyTypeData",
            ref warningCount
        );

        if (errorCount == 0 && warningCount == 0)
        {
            Debug.Log(
                "<color=#4CAF50><b>[Content Validator] PASS:</b></color> " +
                "All ScriptableObject content assets are valid (0 errors, 0 warnings)."
            );
        }
        else
        {
            Debug.LogWarning(
                $"<b>[Content Validator] RESULT:</b> Found {errorCount} error(s) " +
                $"and {warningCount} warning(s). Check details above."
            );
        }
    }

    private static int ValidateBossAttackDefinitions(ref int warningCount)
    {
        int errors = 0;
        string[] guids = AssetDatabase.FindAssets("t:PracticeBossAttackDefinition");
        HashSet<string> seenIds = new HashSet<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            PracticeBossAttackDefinition asset =
                AssetDatabase.LoadAssetAtPath<PracticeBossAttackDefinition>(path);

            if (asset == null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(asset.AttackId))
            {
                Debug.LogError(
                    $"[Validator Error] {asset.name} ({path}): AttackId is empty.",
                    asset
                );
                errors++;
            }
            else
            {
                if (!SnakeCaseRegex.IsMatch(asset.AttackId))
                {
                    Debug.LogWarning(
                        $"[Validator Warning] {asset.name}: AttackId '{asset.AttackId}' " +
                        "should use lowercase snake_case (e.g., boss_radial_burst).",
                        asset
                    );
                    warningCount++;
                }

                if (!seenIds.Add(asset.AttackId))
                {
                    Debug.LogError(
                        $"[Validator Error] {asset.name} ({path}): Duplicate AttackId '{asset.AttackId}'.",
                        asset
                    );
                    errors++;
                }
            }

            if (asset.ProjectilePrefab == null)
            {
                Debug.LogError(
                    $"[Validator Error] {asset.name} ({path}): Missing ProjectilePrefab.",
                    asset
                );
                errors++;
            }

            if (asset.ProjectileCount <= 0 ||
                asset.ProjectileSpeed <= 0f ||
                asset.ProjectileDamage <= 0f ||
                asset.ProjectileLifetime <= 0f)
            {
                Debug.LogError(
                    $"[Validator Error] {asset.name} ({path}): Projectile stats (Count/Speed/Damage/Lifetime) must be > 0.",
                    asset
                );
                errors++;
            }
        }

        return errors;
    }

    private static int ValidateBossPhaseDefinitions(ref int warningCount)
    {
        int errors = 0;
        string[] guids = AssetDatabase.FindAssets("t:PracticeBossPhaseDefinition");
        HashSet<string> seenIds = new HashSet<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            PracticeBossPhaseDefinition asset =
                AssetDatabase.LoadAssetAtPath<PracticeBossPhaseDefinition>(path);

            if (asset == null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(asset.PhaseId))
            {
                Debug.LogError(
                    $"[Validator Error] {asset.name} ({path}): PhaseId is empty.",
                    asset
                );
                errors++;
            }
            else
            {
                if (!SnakeCaseRegex.IsMatch(asset.PhaseId))
                {
                    Debug.LogWarning(
                        $"[Validator Warning] {asset.name}: PhaseId '{asset.PhaseId}' " +
                        "should use lowercase snake_case (e.g., boss_phase_1).",
                        asset
                    );
                    warningCount++;
                }

                if (!seenIds.Add(asset.PhaseId))
                {
                    Debug.LogError(
                        $"[Validator Error] {asset.name} ({path}): Duplicate PhaseId '{asset.PhaseId}'.",
                        asset
                    );
                    errors++;
                }
            }

            if (asset.HealthThreshold <= 0f || asset.HealthThreshold > 1f)
            {
                Debug.LogError(
                    $"[Validator Error] {asset.name} ({path}): HealthThreshold ({asset.HealthThreshold}) must be in (0, 1].",
                    asset
                );
                errors++;
            }

            if (!asset.HasValidAttacks())
            {
                Debug.LogError(
                    $"[Validator Error] {asset.name} ({path}): Attacks list is empty or has no valid attack entries.",
                    asset
                );
                errors++;
            }

            if (asset.PhaseTintColor.a <= 0.01f)
            {
                Debug.LogWarning(
                    $"[Validator Warning] {asset.name}: PhaseTintColor alpha is near 0; the boss will be invisible.",
                    asset
                );
                warningCount++;
            }
        }

        return errors;
    }

    private static int ValidateGenericScriptableObjects(
        string typeName,
        ref int warningCount
    )
    {
        int errors = 0;
        string[] guids = AssetDatabase.FindAssets($"t:{typeName}");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScriptableObject asset =
                AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);

            if (asset == null)
            {
                continue;
            }

            SerializedObject serializedObject = new SerializedObject(asset);
            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;

                if (iterator.propertyType == SerializedPropertyType.ObjectReference &&
                    iterator.name.ToLowerInvariant().Contains("prefab") &&
                    iterator.objectReferenceValue == null)
                {
                    Debug.LogError(
                        $"[Validator Error] {asset.name} ({path}): Field '{iterator.displayName}' is missing a prefab reference (null).",
                        asset
                    );
                    errors++;
                }
            }
        }

        return errors;
    }
}
#endif