// Assets/Scripts/Managers/AccountDeletion.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models.Data.Player;
using CosmicRumble.Achievements;
using CosmicRumble.Cloud;
using CosmicRumble.Utilities;
using CosmicRumble.Economy;
using CosmicRumble.Social;

/// <summary>
/// Deletes a player's data on the servers, then on the device. Unity's DeleteAccountAsync removes
/// only the Authentication player, so every other service has to be emptied first, while the
/// player is still signed in. AuthManager.DeleteAccountAsync is the entry point for the game.
///
/// The device is wiped only after every server step succeeded: a failed deletion leaves the local
/// progress alone and can be started again, because each step is harmless when repeated.
/// </summary>
public static class AccountDeletion
{
    /// <summary>Name the leaderboard keeps for a deleted player: a client cannot delete its entry.</summary>
    public const string AnonymousName = "Deleted";

    public readonly struct ServerStep
    {
        public readonly string     Name;
        public readonly Func<Task> Run;
        public ServerStep(string name, Func<Task> run) { Name = name; Run = run; }
    }

    /// <summary>The real server steps. The account comes last: nothing can be deleted without it.</summary>
    public static ServerStep[] ServerSteps() => new[]
    {
        new ServerStep("friends", async () =>
        {
            if (FriendsManager.Instance != null) await FriendsManager.Instance.DeleteAllRelationshipsAsync();
        }),
        new ServerStep("leaderboard", async () =>
        {
            if (LeaderboardManager.Instance != null) await LeaderboardManager.Instance.AnonymiseOwnEntryAsync();
        }),
        new ServerStep("cloud save",
            () => CloudSaveService.Instance.Data.Player.DeleteAllAsync(new DeleteAllOptions())),
        new ServerStep("account", () => AuthenticationService.Instance.DeleteAccountAsync()),
    };

    /// <summary>Runs the steps in order and stops at the first failure. True when all succeeded.</summary>
    public static async Task<bool> RunServerStepsAsync(IEnumerable<ServerStep> steps)
    {
        // A save written while the cloud copy is being deleted would bring it back.
        var cloud = CloudSaveManager.Instance;
        if (cloud != null) await cloud.PausePushesAsync();
        try
        {
            foreach (var step in steps)
            {
                try { await step.Run(); }
                catch (Exception e)
                {
                    Debug.LogWarning($"[AccountDeletion] Step '{step.Name}' failed: {e.GetType().Name}: {e.Message}");
                    return false;
                }
            }
            return true;
        }
        finally
        {
            if (cloud != null) cloud.ResumePushes();
        }
    }

    /// <summary>
    /// Deletes the save files of one player under <paramref name="root"/>. The guest files go too:
    /// they hold the same player's progress from before the account was linked. Files of other
    /// named accounts on the device stay.
    /// </summary>
    public static void WipeLocalFiles(string root, string userFileKey)
    {
        var names = new List<string>(CloudSaveManager.SyncedFileNames) { "achievements_guest.json" };
        try
        {
            // Kept copies of refused saves, and what an interrupted write left behind.
            var own = new List<string>(names);
            if (!string.IsNullOrEmpty(userFileKey)) own.Add($"achievements_{userFileKey}.json");
            foreach (string name in own)
            {
                names.Add(name + ".tmp");
                string copies = Path.GetFileNameWithoutExtension(name) + SignedSave.RejectedMark + "*";
                foreach (string path in Directory.GetFiles(root, copies)) names.Add(Path.GetFileName(path));
            }
        }
        catch (Exception e) { Debug.LogWarning($"[AccountDeletion] Could not list {root}: {e.Message}"); }

        if (!string.IsNullOrEmpty(userFileKey))
        {
            names.Add($"achievements_{userFileKey}.json");
            names.Add(Path.Combine("profiles", userFileKey + ".json"));
        }

        foreach (string name in names)
        {
            try { File.Delete(Path.Combine(root, name)); }   // no error when the file is missing
            catch (Exception e) { Debug.LogWarning($"[AccountDeletion] Could not delete {name}: {e.Message}"); }
        }
    }

    /// <summary>
    /// Clears the player's values from PlayerPrefs. Device settings (sound, language, keys), the
    /// tutorial marker and the list of already granted purchases stay: they describe the device,
    /// and dropping the last one could grant an old order twice.
    /// </summary>
    public static void WipeLocalPrefs(string userFileKey, IEnumerable<string> friendIds)
    {
        LeaderboardManager.ForgetLocalTrophies(userFileKey);
        LeaderboardManager.ForgetLocalTrophies(null);
        AchievementTracker.ForgetLocalCounters(friendIds);
        foreach (string name in CloudSaveManager.SyncedFileNames) SignedSave.Forget(name);
        SignedSave.Forget("achievements_guest.json");
        SignedSave.Forget($"achievements_{userFileKey}.json");
        CloudSyncState.ForgetAll();
        MentorLink.Forget();
        PlayerIdentity.Forget();
        PlayerPrefs.Save();
    }
}
