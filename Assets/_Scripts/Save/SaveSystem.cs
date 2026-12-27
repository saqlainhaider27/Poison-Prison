using System;
using System.Collections.Generic;
using System.IO;
using Esper.ESave;
using Esper.ESave.Threading;
using UnityEngine;

public static class SaveSystem {
    private const string AES_KEY = "yKYSipb65v9jRj+eY/gvWuDRCJUzlMQ1AvqXtnBWzMk=";
    private const string AES_IV = "+YYMCilx3fTFeYEjj1ZjcQ==";
    private const int VERSION = 3;

    public class RunSnapshot {
        public string Character = "";
        public int Wave = 1;
        public int Coins;
        public int TotalEarned;
        public int Health;
        public int Cured;
        public int BestCombo;
        public string[] Weapons = new string[0];
        public string[] RelicIds = new string[0];
        public int[] RelicCounts = new int[0];
        public string[] ShopRelics = new string[0];
        public bool ReviveUsed;
        public string[] BuffIds = new string[0];
        public int[] BuffStacks = new int[0];
        public string SavedAt = "";
        public bool InShop;
        public int[] Result = new int[0];
    }

    public struct Records {
        public int BestWave;
        public int TotalCured;
        public int TotalCoins;
        public int RunsPlayed;
        public int BestCombo;
        public int RunsWon;
    }

    private static SaveFile _file;
    private static bool _opened;

    public static event Action Changed;

    private static SaveFile File {
        get {
            if (!_opened) Open();
            return _file;
        }
    }

    private static void Open() {
        _opened = true;
        var setup = new SaveFileSetupData("progress", SaveFileSetupData.SaveLocation.PersistentDataPath, "Saves",
            SaveFileSetupData.FileType.Json, SaveFileSetupData.EncryptionMethod.AES, AES_KEY, AES_IV, false, false);
        try {
            _file = new SaveFile(setup);
            SaveFileOperation op = _file.operation;
            if (op != null && op.state == SaveFileOperation.OperationState.Failed) {
                BackUpCorrupt(_file.fullPath);
                _file.EmptyFile();
                Flush();
            }
            if (!Has("meta.version")) {
                Set("meta.version", VERSION);
                Flush();
            } else if (Get("meta.version", VERSION) < VERSION) {
                // Unfinished runs from an older version cannot be continued. Records stay.
                Set("meta.version", VERSION);
                ClearRun();
            }
        } catch (Exception e) {
            Debug.LogWarning("Save system unavailable: " + e.Message);
            _file = null;
        }
    }

    private static void BackUpCorrupt(string path) {
        try {
            if (System.IO.File.Exists(path)) System.IO.File.Copy(path, path + ".corrupt", true);
        } catch (IOException) {
        }
    }

    public static bool Available => File != null;

    public static bool Has(string key) => File != null && File.HasData(key);

    public static T Get<T>(string key, T fallback) {
        if (File == null || !File.HasData(key)) return fallback;
        try {
            return File.GetData<T>(key);
        } catch (InvalidCastException) {
            return fallback;
        }
    }

    public static void Set<T>(string key, T value) {
        if (File == null) return;
        File.AddOrUpdateData(key, value);
    }

    public static void Delete(string key) {
        if (File != null && File.HasData(key)) File.DeleteData(key);
    }

    public static void Flush() {
        if (File == null) return;
        File.Save(true);
        Changed?.Invoke();
    }

    public static string SettingsJson {
        get => Get("settings.json", "");
        set {
            Set("settings.json", value ?? "");
            Flush();
        }
    }

    public static string SelectedCharacter {
        get => Get("characters.selected", "");
        set {
            Set("characters.selected", value);
            Flush();
        }
    }

    public static int UnlockedCharacters {
        get => Get("characters.unlocked", 1);
        set {
            Set("characters.unlocked", value);
            Flush();
        }
    }

    public static int BestWaveOf(string character) => Get("characters.best." + character, 0);

    public static bool HasRun => Get("run.active", false);

    public static RunSnapshot LoadRun() {
        if (!HasRun) return null;
        return new RunSnapshot {
            Character = Get("run.character", ""),
            Wave = Mathf.Max(1, Get("run.wave", 1)),
            Coins = Get("run.coins", 0),
            TotalEarned = Get("run.totalEarned", 0),
            Health = Get("run.health", 0),
            Cured = Get("run.cured", 0),
            BestCombo = Get("run.bestCombo", 0),
            Weapons = Get("run.weapons", new string[0]),
            RelicIds = Get("run.relicIds", new string[0]),
            RelicCounts = Get("run.relicCounts", new int[0]),
            ShopRelics = Get("run.shopRelics", new string[0]),
            ReviveUsed = Get("run.reviveUsed", false),
            BuffIds = Get("run.buffIds", new string[0]),
            BuffStacks = Get("run.buffStacks", new int[0]),
            SavedAt = Get("run.savedAt", ""),
            InShop = Get("run.inShop", false),
            Result = Get("run.result", new int[0]),
        };
    }

    public static void SaveRun(RunSnapshot s) {
        if (s == null) return;
        Set("run.active", true);
        Set("run.character", s.Character ?? "");
        Set("run.wave", s.Wave);
        Set("run.coins", s.Coins);
        Set("run.totalEarned", s.TotalEarned);
        Set("run.health", s.Health);
        Set("run.cured", s.Cured);
        Set("run.bestCombo", s.BestCombo);
        Set("run.weapons", s.Weapons ?? new string[0]);
        Set("run.relicIds", s.RelicIds ?? new string[0]);
        Set("run.relicCounts", s.RelicCounts ?? new int[0]);
        Set("run.shopRelics", s.ShopRelics ?? new string[0]);
        Set("run.reviveUsed", s.ReviveUsed);
        Set("run.buffIds", s.BuffIds ?? new string[0]);
        Set("run.buffStacks", s.BuffStacks ?? new int[0]);
        Set("run.savedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        Set("run.inShop", s.InShop);
        Set("run.result", s.Result ?? new int[0]);
        Flush();
    }

    public static void ClearRun() {
        foreach (string k in new[] { "run.active", "run.character", "run.wave", "run.coins", "run.totalEarned", "run.health", "run.cured", "run.bestCombo",
                     "run.inventory", "run.weapons", "run.upgradeIds", "run.upgradeLevels", "run.relicIds", "run.relicCounts", "run.shopRelics", "run.reviveUsed", "run.buffIds", "run.buffStacks", "run.savedAt", "run.inShop", "run.result" }) {
            Delete(k);
        }
        Flush();
    }

    public static Records GetRecords() {
        return new Records {
            BestWave = Get("stats.bestWave", 0),
            TotalCured = Get("stats.totalCured", 0),
            TotalCoins = Get("stats.totalCoins", 0),
            RunsPlayed = Get("stats.runs", 0),
            BestCombo = Get("stats.bestCombo", 0),
            RunsWon = Get("stats.runsWon", 0),
        };
    }

    public static bool RecordRunEnd(int wavesSurvived, int cured, int coins, int bestCombo, bool won, string character) {
        Records r = GetRecords();
        bool newBest = wavesSurvived > r.BestWave;
        Set("stats.bestWave", Mathf.Max(r.BestWave, wavesSurvived));
        Set("stats.totalCured", r.TotalCured + Mathf.Max(0, cured));
        Set("stats.totalCoins", r.TotalCoins + Mathf.Max(0, coins));
        Set("characters.best." + character, Mathf.Max(BestWaveOf(character), wavesSurvived));
        Set("stats.runs", r.RunsPlayed + 1);
        if (won) Set("stats.runsWon", r.RunsWon + 1);
        Set("stats.bestCombo", Mathf.Max(r.BestCombo, bestCombo));
        ClearRun();
        return newBest;
    }

    public static void ResetEverything() {
        if (File == null) return;
        string settings = SettingsJson;
        File.EmptyFile();
        Set("meta.version", VERSION);
        Set("settings.json", settings);
        Flush();
    }

    public static Dictionary<string, int> Zip(string[] ids, int[] values) {
        var d = new Dictionary<string, int>();
        if (ids == null || values == null) return d;
        for (int i = 0; i < ids.Length && i < values.Length; i++) {
            if (!string.IsNullOrEmpty(ids[i])) d[ids[i]] = values[i];
        }
        return d;
    }
}
