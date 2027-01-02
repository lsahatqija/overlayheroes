using System;
using System.IO;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    [Serializable]
    internal sealed class PlayerSave
    {
        internal const int CurrentVersion = 1;
        public int version;
        // Empty arrays represent absent sections without relying on inline null serialization.
        public CampaignRunSave[] adventure = Array.Empty<CampaignRunSave>();
        public CampaignRunSave[] chaos = Array.Empty<CampaignRunSave>();
        public TarotCollectionSave[] tarot = Array.Empty<TarotCollectionSave>();
        public string[] tarotLoadout = Array.Empty<string>();
    }

    internal sealed class PlayerSaveFile
    {
        internal const string FileName = "progression.json";
        internal const string LegacyAdventureKey = "overlayheroes.modes.campaign.checkpoint";
        internal const string LegacyChaosKey = "overlayheroes.modes.chaos.checkpoint";
        internal const string LegacyTarotKey = "overlayheroes.tarot.collection";

        private static readonly object FileLock = new object();
        private readonly string path;
        private readonly Func<string, string> readLegacy;

        internal PlayerSaveFile(string path = null, Func<string, string> readLegacy = null)
        {
            this.path = path;
            this.readLegacy = readLegacy;
            if (path == null && readLegacy == null)
                this.readLegacy = ReadLegacyPreference;
        }

        private string SavePath => path ?? Path.Combine(Application.persistentDataPath, FileName);

        internal bool TryRead(out PlayerSave save)
        {
            lock (FileLock)
            {
                try
                {
                    save = Read();
                    return true;
                }
                catch (Exception exception) when (IsSaveError(exception))
                {
                    Debug.LogWarning($"Player progression could not be loaded. {exception.Message}");
                    save = null;
                    return false;
                }
            }
        }

        internal bool TryUpdate(Action<PlayerSave> update)
        {
            lock (FileLock)
            {
                try
                {
                    PlayerSave save = Read(writeMigration: false);
                    update(save);
                    Write(save);
                    return true;
                }
                catch (Exception exception) when (IsSaveError(exception))
                {
                    Debug.LogWarning($"Player progression could not be saved. {exception.Message}");
                    return false;
                }
            }
        }

        private PlayerSave Read(bool writeMigration = true)
        {
            string json;
            try
            {
                json = File.ReadAllText(SavePath);
            }
            catch (FileNotFoundException)
            {
                return ReadLegacy(writeMigration);
            }
            catch (DirectoryNotFoundException)
            {
                return ReadLegacy(writeMigration);
            }

            PlayerSave save = JsonUtility.FromJson<PlayerSave>(json);
            if (save?.version != PlayerSave.CurrentVersion ||
                !IsValidSlot(save.adventure, CampaignCheckpoint.IsValid) ||
                !IsValidSlot(save.chaos, CampaignCheckpoint.IsValid) ||
                !IsValidSlot(save.tarot, TarotCollectionStore.IsValid))
                throw new InvalidDataException("The progression file is invalid or uses an unsupported version.");
            return save;
        }

        private PlayerSave ReadLegacy(bool writeMigration)
        {
            var save = new PlayerSave { version = PlayerSave.CurrentVersion };
            if (readLegacy == null)
                return save;

            save.adventure = Import<CampaignRunSave>(LegacyAdventureKey, CampaignCheckpoint.IsValid);
            save.chaos = Import<CampaignRunSave>(LegacyChaosKey, CampaignCheckpoint.IsValid);
            save.tarot = Import<TarotCollectionSave>(LegacyTarotKey, TarotCollectionStore.IsValid);
            if (writeMigration && (save.adventure.Length > 0 || save.chaos.Length > 0 || save.tarot.Length > 0))
                Write(save);
            return save;
        }

        private static string ReadLegacyPreference(string key) =>
            PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        private T[] Import<T>(string key, Func<T, bool> isValid) where T : class
        {
            string json = readLegacy(key);
            if (json == null)
                return Array.Empty<T>();

            T value = JsonUtility.FromJson<T>(json);
            if (!isValid(value))
                throw new InvalidDataException($"The legacy progression entry '{key}' could not be migrated.");
            return new[] { value };
        }

        private void Write(PlayerSave save)
        {
            string destination = SavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destination)));
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false), 4096, leaveOpen: true))
                        writer.Write(JsonUtility.ToJson(save, prettyPrint: true));
                    stream.Flush(flushToDisk: true);
                }
                if (File.Exists(destination))
                    File.Replace(temporary, destination, null);
                else
                    File.Move(temporary, destination);
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        private static bool IsValidSlot<T>(T[] slot, Func<T, bool> isValid) =>
            slot != null && (slot.Length == 0 || slot.Length == 1 && isValid(slot[0]));

        private static bool IsSaveError(Exception exception) =>
            exception is IOException || exception is InvalidDataException ||
            exception is UnauthorizedAccessException || exception is ArgumentException;
    }
}
