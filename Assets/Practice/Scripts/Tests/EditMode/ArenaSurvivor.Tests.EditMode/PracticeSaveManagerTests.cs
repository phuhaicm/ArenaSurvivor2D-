using System.IO;
using NUnit.Framework;
using UnityEngine;

public class PracticeSaveManagerTests
{
    private const string LegacyBestScoreKey = "PracticeBestScore";
    private const string LegacyMasterVolumeKey = "PracticeMasterVolume";
    private const string LegacyMusicVolumeKey = "PracticeMusicVolume";
    private const string LegacySfxVolumeKey = "PracticeSfxVolume";

    private GameObject managerObject;
    private PracticeSaveManager saveManager;

    private string originalMainJson;
    private bool hadOriginalMainFile;
    private string originalBackupJson;
    private bool hadOriginalBackupFile;

    private bool hadLegacyBestScore;
    private int originalLegacyBestScore;
    private bool hadLegacyMaster;
    private float originalLegacyMaster;
    private bool hadLegacyMusic;
    private float originalLegacyMusic;
    private bool hadLegacySfx;
    private float originalLegacySfx;

    [SetUp]
    public void SetUp()
    {
        // Sao lưu file save thật và legacy PlayerPrefs trên máy để test 100% độc lập & không làm mất dữ liệu người chơi
        hadOriginalMainFile = File.Exists(PracticeSaveManager.MainSaveFilePath);
        if (hadOriginalMainFile)
        {
            originalMainJson = File.ReadAllText(PracticeSaveManager.MainSaveFilePath);
        }

        hadOriginalBackupFile = File.Exists(PracticeSaveManager.BackupSaveFilePath);
        if (hadOriginalBackupFile)
        {
            originalBackupJson = File.ReadAllText(PracticeSaveManager.BackupSaveFilePath);
        }

        BackupAndClearLegacyPlayerPrefs();
        DeleteTestSaveFiles();
        CreateFreshManager();
    }

    [TearDown]
    public void TearDown()
    {
        DestroyCurrentManager();
        DeleteTestSaveFiles();
        RestoreLegacyPlayerPrefs();

        // Khôi phục lại file save thật của người chơi (nếu có trước khi test)
        if (hadOriginalMainFile)
        {
            File.WriteAllText(PracticeSaveManager.MainSaveFilePath, originalMainJson);
        }

        if (hadOriginalBackupFile)
        {
            File.WriteAllText(PracticeSaveManager.BackupSaveFilePath, originalBackupJson);
        }
    }

    private void BackupAndClearLegacyPlayerPrefs()
    {
        hadLegacyBestScore = PlayerPrefs.HasKey(LegacyBestScoreKey);
        if (hadLegacyBestScore)
        {
            originalLegacyBestScore = PlayerPrefs.GetInt(LegacyBestScoreKey, 0);
            PlayerPrefs.DeleteKey(LegacyBestScoreKey);
        }

        hadLegacyMaster = PlayerPrefs.HasKey(LegacyMasterVolumeKey);
        if (hadLegacyMaster)
        {
            originalLegacyMaster = PlayerPrefs.GetFloat(LegacyMasterVolumeKey, 1f);
            PlayerPrefs.DeleteKey(LegacyMasterVolumeKey);
        }

        hadLegacyMusic = PlayerPrefs.HasKey(LegacyMusicVolumeKey);
        if (hadLegacyMusic)
        {
            originalLegacyMusic = PlayerPrefs.GetFloat(LegacyMusicVolumeKey, 0.8f);
            PlayerPrefs.DeleteKey(LegacyMusicVolumeKey);
        }

        hadLegacySfx = PlayerPrefs.HasKey(LegacySfxVolumeKey);
        if (hadLegacySfx)
        {
            originalLegacySfx = PlayerPrefs.GetFloat(LegacySfxVolumeKey, 1f);
            PlayerPrefs.DeleteKey(LegacySfxVolumeKey);
        }
    }

    private void RestoreLegacyPlayerPrefs()
    {
        if (hadLegacyBestScore) PlayerPrefs.SetInt(LegacyBestScoreKey, originalLegacyBestScore);
        if (hadLegacyMaster) PlayerPrefs.SetFloat(LegacyMasterVolumeKey, originalLegacyMaster);
        if (hadLegacyMusic) PlayerPrefs.SetFloat(LegacyMusicVolumeKey, originalLegacyMusic);
        if (hadLegacySfx) PlayerPrefs.SetFloat(LegacySfxVolumeKey, originalLegacySfx);
    }

    private void CreateFreshManager()
    {
        DestroyCurrentManager();
        managerObject = new GameObject("Test_PracticeSaveManager");
        saveManager = managerObject.AddComponent<PracticeSaveManager>();
    }

    private void DestroyCurrentManager()
    {
        if (managerObject != null)
        {
            Object.DestroyImmediate(managerObject);
            managerObject = null;
            saveManager = null;
        }
    }

    private static void DeleteTestSaveFiles()
    {
        if (File.Exists(PracticeSaveManager.MainSaveFilePath))
        {
            File.Delete(PracticeSaveManager.MainSaveFilePath);
        }

        if (File.Exists(PracticeSaveManager.BackupSaveFilePath))
        {
            File.Delete(PracticeSaveManager.BackupSaveFilePath);
        }

        if (File.Exists(PracticeSaveManager.TempSaveFilePath))
        {
            File.Delete(PracticeSaveManager.TempSaveFilePath);
        }
    }

    [Test]
    public void SaveAndReload_PersistsVolumeSettingsAndStatisticsToJson()
    {
        saveManager.SaveVolumeSettings(0.65f, 0.4f, 0.9f);
        saveManager.RecordCompletedRun(
            isVictory: true,
            survivalTime: 185.5f,
            kills: 142,
            finalScore: 2500,
            highestLevelReached: 11
        );

        // Khởi tạo lại SaveManager từ đầu để đọc lại từ file JSON trên đĩa
        CreateFreshManager();

        Assert.AreEqual(0.65f, saveManager.Data.settings.masterVolume, 0.001f);
        Assert.AreEqual(0.4f, saveManager.Data.settings.musicVolume, 0.001f);
        Assert.AreEqual(0.9f, saveManager.Data.settings.sfxVolume, 0.001f);
        Assert.AreEqual(1, saveManager.Data.statistics.wins);
        Assert.AreEqual(142, saveManager.Data.statistics.totalKills);
        Assert.AreEqual(2500, saveManager.Data.statistics.bestScore);
        Assert.AreEqual(11, saveManager.Data.statistics.highestLevel);
    }

    [Test]
    public void LoadSaveData_WhenMainJsonCorrupted_RecoversFromBackupFile()
    {
        // Lần lưu 1: tạo file chính hợp lệ với BestScore = 1234
        saveManager.SetBestScore(1234, saveImmediately: true);
        // Lần lưu 2: Atomic Save sẽ tự đẩy bản 1234 sang file .bak trước khi ghi đè file chính
        saveManager.SaveVolumeSettings(0.5f, 0.5f, 0.5f);

        Assert.IsTrue(File.Exists(PracticeSaveManager.BackupSaveFilePath));

        // Cố tình làm hỏng file JSON chính
        File.WriteAllText(PracticeSaveManager.MainSaveFilePath, "{ CORRUPTED_JSON_DATA !!!");

        // Tắt tạm logger trong phạm vi gọi LoadSaveData() để không xả cảnh báo vàng giả vào Console khi cố tình phá JSON
        bool previousLogEnabled = Debug.unityLogger.logEnabled;
        try
        {
            Debug.unityLogger.logEnabled = false;
            CreateFreshManager();
            // Trong EditMode, AddComponent không tự chạy Awake() -> gọi LoadSaveData() ngay tại đây để khôi phục từ .bak
            saveManager.LoadSaveData();
        }
        finally
        {
            Debug.unityLogger.logEnabled = previousLogEnabled;
        }

        Assert.AreEqual(1234, saveManager.GetBestScore());
    }

    [Test]
    public void SetBestScore_RamThenFlushImmediately_PersistsNewRecordToDisk()
    {
        // Giả lập lúc đang chiến đấu: cập nhật kỷ lục trên RAM (0 Disk I/O)
        saveManager.SetBestScore(9999, saveImmediately: false);
        Assert.AreEqual(9999, saveManager.GetBestScore());

        // Giả lập lúc Pause -> Back to Menu: flush kỷ lục đang có trên RAM xuống đĩa
        saveManager.SetBestScore(9999, saveImmediately: true);

        // Reload lại từ đĩa -> kỷ lục 9999 phải được lưu đầy đủ
        CreateFreshManager();

        Assert.AreEqual(9999, saveManager.GetBestScore());
    }
}
