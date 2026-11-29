using System;
using System.IO;
using UnityEngine;

namespace UnboxIt
{
    [Serializable]
    public class RunStats
    {
        public bool TimerStarted;
        public bool TimerLocked;
        public float ElapsedSeconds;
        public float[] LayerSplitSeconds = new float[5];
        public bool[] LayerCompleted = new bool[5];
        public float TotalScrapKg;
        public int BubblesPopped;
        public int KnifeBladesBroken;
        public int TotalMoneyEarned;
        public int TotalMoneySpent;
        public bool UsedFloorRobot;
        public bool RandomizedMode;
        public int NotesReadCount;
        public int CratesOpened;
        public int KeyShardsFound;
        public int HazardsDefused;
        public int MimicsNeutralized;
        public int RobotKnockouts;

        public void Reset(bool randomizedMode)
        {
            TimerStarted = false;
            TimerLocked = false;
            ElapsedSeconds = 0f;
            for (int i = 0; i < 5; i++)
            {
                LayerSplitSeconds[i] = 0f;
                LayerCompleted[i] = false;
            }
            TotalScrapKg = 0f;
            BubblesPopped = 0;
            KnifeBladesBroken = 0;
            TotalMoneyEarned = 0;
            TotalMoneySpent = 0;
            UsedFloorRobot = false;
            RandomizedMode = randomizedMode;
            NotesReadCount = 0;
            CratesOpened = 0;
            KeyShardsFound = 0;
            HazardsDefused = 0;
            MimicsNeutralized = 0;
            RobotKnockouts = 0;
        }
    }

    [Serializable]
    public class PersonalBestRecord
    {
        public bool HasRecord;
        public float BestTotalSeconds;
        public float[] BestSplitSeconds = new float[5];
        public string BestRankCode = "-";
        public int CompletedRunsCount;
    }

    public static class PersonalBestStorage
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "unboxit_personal_best.json");

        public static PersonalBestRecord Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    PersonalBestRecord loaded = JsonUtility.FromJson<PersonalBestRecord>(json);
                    if (loaded != null)
                    {
                        if (loaded.BestSplitSeconds == null || loaded.BestSplitSeconds.Length != 5)
                            loaded.BestSplitSeconds = new float[5];
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[UnboxIt] Không đọc được file kỷ lục cá nhân: {ex.Message}");
            }

            return new PersonalBestRecord();
        }

        public static bool SaveIfImproved(RunStats stats, string rankCode, out PersonalBestRecord updated)
        {
            updated = Load();
            updated.CompletedRunsCount++;
            bool isNewPb = !updated.HasRecord || stats.ElapsedSeconds < updated.BestTotalSeconds;

            if (isNewPb)
            {
                updated.HasRecord = true;
                updated.BestTotalSeconds = stats.ElapsedSeconds;
                updated.BestRankCode = rankCode;
                for (int i = 0; i < 5; i++)
                {
                    updated.BestSplitSeconds[i] = stats.LayerSplitSeconds[i];
                }
            }

            try
            {
                string tmpPath = FilePath + ".tmp";
                string json = JsonUtility.ToJson(updated, true);
                File.WriteAllText(tmpPath, json);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmpPath, FilePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[UnboxIt] Không lưu được kỷ lục cá nhân: {ex.Message}");
            }

            return isNewPb;
        }
    }

    public static class SpeedrunFormatter
    {
        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int totalCentiseconds = Mathf.FloorToInt(seconds * 100f);
            int cs = totalCentiseconds % 100;
            int totalSec = totalCentiseconds / 100;
            int sec = totalSec % 60;
            int totalMin = totalSec / 60;
            int min = totalMin % 60;
            int hours = totalMin / 60;

            if (hours > 0)
                return string.Format("{0:00}:{1:00}:{2:00}.{3:00}", hours, min, sec, cs);
            return string.Format("{0:00}:{1:00}.{2:00}", min, sec, cs);
        }

        public static string FormatDelta(float deltaSeconds)
        {
            string sign = deltaSeconds <= 0f ? "-" : "+";
            return sign + FormatTime(Mathf.Abs(deltaSeconds));
        }

        public static void EvaluateRank(float totalSeconds, out string code, out string title)
        {
            if (totalSeconds <= GameBalanceConfig.RankSPlusMaxSeconds)
            {
                code = "S+";
                title = "Hỏa Tốc (S+)";
            }
            else if (totalSeconds <= GameBalanceConfig.RankAMaxSeconds)
            {
                code = "A";
                title = "Giao Nhanh (A)";
            }
            else if (totalSeconds <= GameBalanceConfig.RankBMaxSeconds)
            {
                code = "B";
                title = "Tiêu Chuẩn (B)";
            }
            else
            {
                code = "C";
                title = "Chậm Hơn Bưu Điện (C)";
            }
        }
    }

    public static class UnboxItEvents
    {
        public static event Action<int> OnMoneyChanged;
        public static event Action<int, int> OnBagChanged;
        public static event Action<ToolId> OnToolChanged;
        public static event Action<UpgradeId, int> OnUpgradePurchased;
        public static event Action<int, LayerType, float> OnLayerCompleted;
        public static event Action<string, Color> OnToastMessage;
        public static event Action<string, string> OnNoteOpened;
        public static event Action<float> OnCameraTrauma;
        public static event Action<float, float> OnRobotArmorChanged;
        public static event Action<int, int, bool> OnKeyProgressChanged;
        public static event Action<string, Color> OnHazardAlert;

        public static void RaiseMoneyChanged(int money) => OnMoneyChanged?.Invoke(money);
        public static void RaiseBagChanged(int count, int capacity) => OnBagChanged?.Invoke(count, capacity);
        public static void RaiseToolChanged(ToolId tool) => OnToolChanged?.Invoke(tool);
        public static void RaiseUpgradePurchased(UpgradeId id, int level) => OnUpgradePurchased?.Invoke(id, level);
        public static void RaiseLayerCompleted(int slotIndex, LayerType layerType, float splitSeconds) => OnLayerCompleted?.Invoke(slotIndex, layerType, splitSeconds);
        public static void RaiseToast(string message, Color color) => OnToastMessage?.Invoke(message, color);
        public static void RaiseNoteOpened(string title, string body) => OnNoteOpened?.Invoke(title, body);
        public static void RaiseCameraTrauma(float amount) => OnCameraTrauma?.Invoke(amount);
        public static void RaiseRobotArmorChanged(float current, float max) => OnRobotArmorChanged?.Invoke(current, max);
        public static void RaiseKeyProgressChanged(int shards, int required, bool hasMasterKey) => OnKeyProgressChanged?.Invoke(shards, required, hasMasterKey);
        public static void RaiseHazardAlert(string alert, Color color) => OnHazardAlert?.Invoke(alert, color);

        public static void ClearAll()
        {
            OnMoneyChanged = null;
            OnBagChanged = null;
            OnToolChanged = null;
            OnUpgradePurchased = null;
            OnLayerCompleted = null;
            OnToastMessage = null;
            OnNoteOpened = null;
            OnCameraTrauma = null;
            OnRobotArmorChanged = null;
            OnKeyProgressChanged = null;
            OnHazardAlert = null;
        }
    }
}
