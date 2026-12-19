using System;
using System.IO;
using SugarShack.Core;
using UnityEngine;

namespace SugarShack
{
    /// <summary>
    /// Where save data lives. Files for PC and mobile; consoles will need their
    /// own implementation of this interface (platform save APIs) before release.
    /// </summary>
    public interface ISaveStorage
    {
        bool TryRead(out string json);
        void Write(string json);
        void Delete();
    }

    public class FileSaveStorage : ISaveStorage
    {
        readonly string path;

        public FileSaveStorage(string fileName = "save.json")
        {
            path = Path.Combine(Application.persistentDataPath, fileName);
        }

        public bool TryRead(out string json)
        {
            json = null;
            try
            {
                if (!File.Exists(path)) return false;
                json = File.ReadAllText(path);
                return !string.IsNullOrEmpty(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SugarShack] Could not read save: {e.Message}");
                return false;
            }
        }

        public void Write(string json)
        {
            try
            {
                // Write to a temp file first so a crash mid-write never corrupts the save.
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SugarShack] Could not write save: {e.Message}");
            }
        }

        public void Delete()
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SugarShack] Could not delete save: {e.Message}");
            }
        }
    }

    public static class SaveSystem
    {
        static ISaveStorage storage;

        public static ISaveStorage Storage
        {
            get => storage ?? (storage = new FileSaveStorage());
            set => storage = value;
        }

        public static GameState LoadOrNew(out bool loaded)
        {
            loaded = false;
            if (Storage.TryRead(out string json))
            {
                try
                {
                    var state = JsonUtility.FromJson<GameState>(json);
                    if (state != null && state.trees != null && state.trees.Count > 0)
                    {
                        Migrate(state);
                        loaded = true;
                        return state;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SugarShack] Save was unreadable, starting fresh: {e.Message}");
                }
            }
            return GameState.NewGame();
        }

        public static void Save(GameState state)
        {
            state.version = GameState.CurrentVersion;
            state.lastSavedUtcTicks = DateTime.UtcNow.Ticks;
            Storage.Write(JsonUtility.ToJson(state));
        }

        public static void Delete() => Storage.Delete();

        static void Migrate(GameState state)
        {
            // Version 1 is the first format. Add upgrade steps here as the format changes.
            state.version = GameState.CurrentVersion;
        }
    }
}
