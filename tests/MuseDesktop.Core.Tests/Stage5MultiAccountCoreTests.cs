using MuseDesktop.Core.Models;
using MuseDesktop.Core.Paths;
using MuseDesktop.Core.Services;

namespace MuseDesktop.Core.Tests;

public sealed class Stage5MultiAccountCoreTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "MuseDesktop_Stage5_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ProfileStore_CreatesDefaultMuseProfileAndInheritsZoom()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();

        var marker = Path.Combine(paths.MuseProfileDirectory, "existing-session.dat");
        File.WriteAllText(marker, "muse-v1");

        var legacySettings = new AppSettings
        {
            ZoomMuse = 1.25
        };

        var store = new ProfileStore(paths);
        var loaded = store.LoadOrMigrate(legacySettings);

        Assert.True(File.Exists(paths.ProfilesFilePath));
        var muse = Assert.Single(loaded);
        Assert.Equal(ProfileStore.DefaultMuseProfileId, muse.Id);
        Assert.Equal("Default", muse.Name);
        Assert.Equal(ServiceId.Muse, muse.ServiceId);
        Assert.Equal("muse", muse.FolderName);
        Assert.Equal(1.25, muse.ZoomFactor);
        Assert.True(muse.IsDefault);
        Assert.True(File.Exists(Path.Combine(store.GetProfileDirectoryPath(muse), "existing-session.dat")));
    }

    [Fact]
    public void ProfileStore_CreatesRenamesUpdatesZoomAndPersistsMultiAccountProfiles()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();
        var store = new ProfileStore(paths);
        store.LoadOrMigrate();

        var workMuse = store.CreateProfile(ServiceId.Muse, "  Work   Account  ", "#3fb950");
        var studioMuse = store.CreateProfile(ServiceId.Muse, "Studio", "invalid-color");

        Assert.Equal("Work Account", workMuse.Name);
        Assert.Equal("#3fb950", workMuse.AccentColor);
        Assert.StartsWith("muse-work-account-", workMuse.Id, StringComparison.Ordinal);
        Assert.True(Directory.Exists(store.GetProfileDirectoryPath(workMuse)));

        Assert.Equal("Studio", studioMuse.Name);
        Assert.Equal(ProfileColorPalette.DefaultMuseColor, studioMuse.AccentColor);
        Assert.True(Directory.Exists(store.GetProfileDirectoryPath(studioMuse)));

        var renamed = store.RenameProfile(workMuse.Id, "Muse Kerja", "#d29922");
        Assert.Equal("Muse Kerja", renamed.Name);
        Assert.Equal("#d29922", renamed.AccentColor);
        Assert.Equal(workMuse.FolderName, renamed.FolderName);

        Assert.True(store.UpdateZoom(workMuse.Id, 2.5)); // Clamped to 2.0
        var usedAt = new DateTimeOffset(2026, 12, 18, 1, 30, 0, TimeSpan.Zero);
        Assert.True(store.MarkUsed(workMuse.Id, usedAt));

        var reloadedStore = new ProfileStore(paths);
        var all = reloadedStore.LoadOrMigrate();
        Assert.Equal(3, all.Count);

        var reloadedWork = reloadedStore.FindById(workMuse.Id);
        Assert.NotNull(reloadedWork);
        Assert.Equal("Muse Kerja", reloadedWork!.Name);
        Assert.Equal("#d29922", reloadedWork.AccentColor);
        Assert.Equal(2.0, reloadedWork.ZoomFactor);
        Assert.Equal(usedAt, reloadedWork.LastUsedUtc);
        Assert.Equal(3, reloadedStore.GetByService(ServiceId.Muse).Count);
    }

    [Fact]
    public void ProfileStore_DeleteBlocksRunningOrLastRemainingProfileAndCleansFolder()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();
        var store = new ProfileStore(paths);
        store.LoadOrMigrate();

        var extra = store.CreateProfile(ServiceId.Muse, "Temporary");
        var extraDir = store.GetProfileDirectoryPath(extra);
        File.WriteAllText(Path.Combine(extraDir, "cache.bin"), "data");

        // Running profile cannot be deleted.
        var runningResult = store.DeleteProfile(extra.Id, isCurrentlyRunning: true);
        Assert.False(runningResult.Success);
        Assert.True(Directory.Exists(extraDir));

        // Stopped profile is deleted along with its folder.
        var deletedResult = store.DeleteProfile(extra.Id, isCurrentlyRunning: false);
        Assert.True(deletedResult.Success);
        Assert.True(deletedResult.FolderDeleted);
        Assert.False(Directory.Exists(extraDir));
        Assert.Null(store.FindById(extra.Id));

        // Deleting the last remaining profile is blocked.
        var deleteLast = store.DeleteProfile(ProfileStore.DefaultMuseProfileId, isCurrentlyRunning: false);
        Assert.False(deleteLast.Success);
        Assert.Single(store.GetAll());
    }

    [Fact]
    public void ProfileStore_RecoversFromCorruptJsonAndRejectsUnsafeFolderNames()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();

        // Corrupt JSON triggers backup + fallback to default Muse profile.
        File.WriteAllText(paths.ProfilesFilePath, "{ broken json");
        var store = new ProfileStore(paths);
        var recovered = store.LoadOrMigrate();
        Assert.Single(recovered);
        Assert.Contains(Directory.GetFiles(paths.DataDirectory), f => Path.GetFileName(f).StartsWith("profiles.json.corrupt.", StringComparison.Ordinal));

        // Unsafe / traversal / _shared folder names must be stripped on load.
        var poisonedJson = """
        {
          "SchemaVersion": 1,
          "Profiles": [
            { "Id": "evil1", "Name": "Evil", "ServiceId": "Muse", "FolderName": "../outside", "AccentColor": "#58a6ff", "ZoomFactor": 1.0 },
            { "Id": "evil2", "Name": "Shared", "ServiceId": "Muse", "FolderName": "_shared", "AccentColor": "#58a6ff", "ZoomFactor": 1.0 },
            { "Id": "valid1", "Name": "Valid", "ServiceId": "Muse", "FolderName": "muse-valid", "AccentColor": "#3fb950", "ZoomFactor": 1.1 }
          ]
        }
        """;
        File.WriteAllText(paths.ProfilesFilePath, poisonedJson);

        var strictStore = new ProfileStore(paths);
        var sanitized = strictStore.LoadOrMigrate();
        var onlyValid = Assert.Single(sanitized);
        Assert.Equal("valid1", onlyValid.Id);
        Assert.Equal("muse-valid", onlyValid.FolderName);
    }

    [Fact]
    public void PortablePaths_TryResolveProfileDirectory_BlocksTraversalAndReservedNames()
    {
        var paths = new PortablePaths(_tempRoot);

        Assert.True(paths.TryResolveProfileDirectory("muse-work-1234", out var validPath));
        Assert.StartsWith(paths.ProfilesDirectory, validPath, StringComparison.OrdinalIgnoreCase);

        Assert.False(paths.TryResolveProfileDirectory("_shared", out _));
        Assert.False(paths.TryResolveProfileDirectory("..", out _));
        Assert.False(paths.TryResolveProfileDirectory("../settings.json", out _));
        Assert.False(paths.TryResolveProfileDirectory("nested\\sub", out _));
        Assert.False(paths.TryResolveProfileDirectory("nested/sub", out _));
        Assert.False(paths.TryResolveProfileDirectory(@"C:\Windows", out _));
        Assert.Throws<ArgumentException>(() => paths.GetProfileDirectory("../escape"));
    }

    [Fact]
    public void LaunchArgumentParser_ParsesCliAndIpcPayloadsSafely()
    {
        var launcher = LaunchArgumentParser.ParseCommandLine(["--launcher"]);
        Assert.Equal(LaunchRequestKind.Launcher, launcher.Kind);
        Assert.Equal("LAUNCHER", LaunchArgumentParser.SerializeIpcCommand(launcher));

        var single = LaunchArgumentParser.ParseCommandLine(["--profile", "muse-work-12ab"]);
        Assert.Equal(LaunchRequestKind.SingleProfile, single.Kind);
        Assert.Equal("muse-work-12ab", single.PrimaryProfileId);
        var singleIpc = LaunchArgumentParser.SerializeIpcCommand(single);
        Assert.Equal("PROFILE:muse-work-12ab", singleIpc);
        Assert.Equal(single, LaunchArgumentParser.ParseIpcCommand(singleIpc));

        var split = LaunchArgumentParser.ParseCommandLine(["--split=muse-default,muse-work-12ab"]);
        Assert.Equal(LaunchRequestKind.SplitProfiles, split.Kind);
        Assert.Equal("muse-default", split.PrimaryProfileId);
        Assert.Equal("muse-work-12ab", split.SecondaryProfileId);
        var splitIpc = LaunchArgumentParser.SerializeIpcCommand(split);
        Assert.Equal("SPLIT:muse-default:muse-work-12ab", splitIpc);
        Assert.Equal(split, LaunchArgumentParser.ParseIpcCommand(splitIpc));

        // Duplicate split profile or unsafe characters fall back safely to Default.
        Assert.Equal(LaunchRequestKind.Default, LaunchArgumentParser.ParseCommandLine(["--split=muse-default,muse-default"]).Kind);
        Assert.Equal(LaunchRequestKind.Default, LaunchArgumentParser.ParseCommandLine(["--profile=../evil"]).Kind);
        Assert.Equal(LaunchRequestKind.Default, LaunchArgumentParser.ParseIpcCommand("PROFILE:../evil").Kind);
    }

    [Fact]
    public void ProfileStore_DeleteRemovesReadOnlyNestedFilesImmediately()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();
        var store = new ProfileStore(paths);
        store.LoadOrMigrate();

        var profile = store.CreateProfile(ServiceId.Muse, "ReadOnlyTest");
        var dir = store.GetProfileDirectoryPath(profile);
        var nestedDir = Path.Combine(dir, "Network", "Cache");
        Directory.CreateDirectory(nestedDir);

        var readOnlyFile = Path.Combine(nestedDir, "Cookies");
        File.WriteAllText(readOnlyFile, "cookie-bytes");
        File.SetAttributes(readOnlyFile, FileAttributes.ReadOnly);

        var result = store.DeleteProfile(profile.Id, isCurrentlyRunning: false, deleteProfileFolder: true);

        Assert.True(result.Success);
        Assert.True(result.FolderDeleted);
        Assert.False(result.PendingCleanupOnExit);
        Assert.False(Directory.Exists(dir));
        Assert.Empty(store.GetPendingDeletedFolders());
    }

    [Fact]
    public void ProfileStore_DeleteDefersLockedFolderAndPurgesAfterUnlock()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();
        var store = new ProfileStore(paths);
        store.LoadOrMigrate();

        var profile = store.CreateProfile(ServiceId.Muse, "LockedWebView2Profile");
        var dir = store.GetProfileDirectoryPath(profile);
        var unlockedFile = Path.Combine(dir, "Preferences");
        var lockFile = Path.Combine(dir, "LOCK");
        File.WriteAllText(unlockedFile, "{}");
        File.WriteAllText(lockFile, "lock");

        using (var lockHandle = new FileStream(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var result = store.DeleteProfile(profile.Id, isCurrentlyRunning: false, deleteProfileFolder: true);

            Assert.True(result.Success);
            Assert.False(result.FolderDeleted);
            Assert.True(result.PendingCleanupOnExit);
            Assert.Null(store.FindById(profile.Id));
            Assert.False(File.Exists(unlockedFile));
            Assert.True(Directory.Exists(dir));
            Assert.Contains(profile.FolderName, store.GetPendingDeletedFolders());
        }

        var reloadedStore = new ProfileStore(paths);
        reloadedStore.LoadOrMigrate();
        var purged = reloadedStore.PurgePendingDeletedFolders();

        Assert.Contains(profile.FolderName, purged);
        Assert.False(Directory.Exists(dir));
        Assert.Empty(reloadedStore.GetPendingDeletedFolders());
    }

    [Fact]
    public void PortablePaths_EnsureDirectories_DoesNotRecreateDeletedDefaultFolderAfterMigration()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();
        var store = new ProfileStore(paths);
        store.LoadOrMigrate();

        var work = store.CreateProfile(ServiceId.Muse, "Work");
        Assert.True(Directory.Exists(store.GetProfileDirectoryPath(work)));

        // Delete default Muse profile (while Work remains).
        var deleted = store.DeleteProfile(ProfileStore.DefaultMuseProfileId, isCurrentlyRunning: false, deleteProfileFolder: true);
        Assert.True(deleted.Success);
        Assert.True(deleted.FolderDeleted);
        Assert.False(Directory.Exists(paths.MuseProfileDirectory));

        // Subsequent app startup calling EnsureDirectories() must NOT recreate data/profiles/muse.
        paths.EnsureDirectories();
        Assert.False(Directory.Exists(paths.MuseProfileDirectory));
    }

    [Fact]
    public void ProfileStore_MoveProfileReordersPersistsAndIgnoresNoOps()
    {
        var paths = new PortablePaths(_tempRoot);
        paths.EnsureDirectories();
        var store = new ProfileStore(paths);
        store.LoadOrMigrate();

        var work = store.CreateProfile(ServiceId.Muse, "Work");
        var studio = store.CreateProfile(ServiceId.Muse, "Studio");
        var personal = store.CreateProfile(ServiceId.Muse, "Personal");
        // Initial order: [muse-default, work, studio, personal]

        // No-op moves should return false without altering order.
        Assert.False(store.MoveProfile(ProfileStore.DefaultMuseProfileId, ProfileStore.DefaultMuseProfileId, false));
        Assert.False(store.MoveProfile(ProfileStore.DefaultMuseProfileId, work.Id, insertAfter: false));
        Assert.False(store.MoveProfile(work.Id, ProfileStore.DefaultMuseProfileId, insertAfter: true));
        Assert.False(store.MoveProfile("unknown-id", work.Id, false));

        // Move "studio" before "muse-default" -> [studio, muse-default, work, personal]
        Assert.True(store.MoveProfile(studio.Id, ProfileStore.DefaultMuseProfileId, insertAfter: false));
        Assert.Equal(
            [studio.Id, ProfileStore.DefaultMuseProfileId, work.Id, personal.Id],
            store.GetAll().Select(p => p.Id).ToArray());

        // Move "muse-default" after "personal" -> [studio, work, personal, muse-default]
        Assert.True(store.MoveProfile(ProfileStore.DefaultMuseProfileId, personal.Id, insertAfter: true));

        // Reload from disk to verify persisted order.
        var reloaded = new ProfileStore(paths);
        reloaded.LoadOrMigrate();
        Assert.Equal(
            [studio.Id, work.Id, personal.Id, ProfileStore.DefaultMuseProfileId],
            reloaded.GetAll().Select(p => p.Id).ToArray());
    }

    [Fact]
    public void TaskbarIdentityHelper_BuildsDistinctSafeAppIdsAndRelaunchCommands()
    {
        var singleId = TaskbarIdentityHelper.BuildProfileAppId("muse-work-a1b2c3");
        Assert.Equal("AKZTeam.MuseDesktop.Profile.muse-work-a1b2c3", singleId);
        Assert.NotEqual(TaskbarIdentityHelper.LauncherAppId, singleId);

        var splitId = TaskbarIdentityHelper.BuildSplitAppId("muse-default", "muse-work-a1b2c3");
        Assert.Equal("AKZTeam.MuseDesktop.Split.muse-default.muse-work-a1b2c3", splitId);
        Assert.NotEqual(singleId, splitId);

        // Very long profile IDs must be bounded under Windows' 128-char AppUserModelID limit.
        var longId = new string('x', 150);
        var boundedSingle = TaskbarIdentityHelper.BuildProfileAppId(longId);
        var boundedSplit = TaskbarIdentityHelper.BuildSplitAppId(longId, longId);
        Assert.True(boundedSingle.Length <= 120);
        Assert.True(boundedSplit.Length <= 120);

        Assert.Equal("\"C:\\Apps\\MuseDesktop.exe\" --profile muse-default",
            TaskbarIdentityHelper.BuildRelaunchCommand(@"C:\Apps\MuseDesktop.exe", "--profile muse-default"));
        Assert.Equal(string.Empty, TaskbarIdentityHelper.BuildRelaunchCommand(null, "--launcher"));

        var splitIconName = TaskbarIdentityHelper.BuildSplitIconFileName("muse-default", "muse-work-a1b2c3");
        Assert.StartsWith("split-", splitIconName, StringComparison.Ordinal);
        Assert.EndsWith(".ico", splitIconName, StringComparison.Ordinal);
    }

    [Fact]
    public void TaskbarIdentityHelper_BuildsCacheBustingToastLogoFileNames()
    {
        Assert.Equal("toast-muse-3fb950.png",
            TaskbarIdentityHelper.BuildToastLogoFileName(ServiceId.Muse, "#3FB950"));
        Assert.Equal("toast-muse-58a6ff.png",
            TaskbarIdentityHelper.BuildToastLogoFileName(ServiceId.Muse, "not-a-color"));

        var profile = new AccountProfile
        {
            Id = "muse-work",
            Name = "Work",
            ServiceId = ServiceId.Muse,
            FolderName = "muse-work",
            AccentColor = "#db61a2"
        };
        var beforeEdit = TaskbarIdentityHelper.BuildToastLogoFileName(profile);
        Assert.Equal("toast-muse-db61a2.png", beforeEdit);

        profile.AccentColor = "#d29922";
        var afterEdit = TaskbarIdentityHelper.BuildToastLogoFileName(profile);
        Assert.Equal("toast-muse-d29922.png", afterEdit);
        Assert.NotEqual(beforeEdit, afterEdit);
    }

    [Fact]
    public void TaskbarIdentityHelper_EvaluatesPerWindowBackgroundStateAcrossSameProcessWindows()
    {
        const uint appPid = 4200;
        const uint workWebViewPid = 8801;
        const uint personalWebViewPid = 8802;
        const nint workHwnd = 1001;
        const nint personalHwnd = 1002;
        const nint externalHwnd = 9999;

        bool IsWorkWebView(uint pid) => pid == workWebViewPid;

        // 1. Muse Work window itself is in the foreground -> NOT background.
        Assert.False(TaskbarIdentityHelper.EvaluateWindowBackgroundState(
            isVisible: true, isMinimized: false,
            targetHwnd: workHwnd, foregroundHwnd: workHwnd,
            foregroundRootHwnd: workHwnd, foregroundRootOwnerHwnd: workHwnd,
            foregroundProcessId: appPid, currentProcessId: appPid,
            isWindowOwnedProcess: IsWorkWebView));

        // 2. Modal dialog owned by Muse Work is in the foreground -> NOT background.
        Assert.False(TaskbarIdentityHelper.EvaluateWindowBackgroundState(
            isVisible: true, isMinimized: false,
            targetHwnd: workHwnd, foregroundHwnd: 5555,
            foregroundRootHwnd: 5555, foregroundRootOwnerHwnd: workHwnd,
            foregroundProcessId: appPid, currentProcessId: appPid,
            isWindowOwnedProcess: IsWorkWebView));

        // 3. Another Muse Desktop window (Personal or Launcher) in the SAME process is in foreground -> Work IS background!
        Assert.True(TaskbarIdentityHelper.EvaluateWindowBackgroundState(
            isVisible: true, isMinimized: false,
            targetHwnd: workHwnd, foregroundHwnd: personalHwnd,
            foregroundRootHwnd: personalHwnd, foregroundRootOwnerHwnd: personalHwnd,
            foregroundProcessId: appPid, currentProcessId: appPid,
            isWindowOwnedProcess: IsWorkWebView));

        // 4. Detached WebView2 DevTools owned by THIS Muse Work window -> NOT background.
        Assert.False(TaskbarIdentityHelper.EvaluateWindowBackgroundState(
            isVisible: true, isMinimized: false,
            targetHwnd: workHwnd, foregroundHwnd: 7777,
            foregroundRootHwnd: 7777, foregroundRootOwnerHwnd: 7777,
            foregroundProcessId: workWebViewPid, currentProcessId: appPid,
            isWindowOwnedProcess: IsWorkWebView));

        // 5. Detached WebView2 DevTools owned by ANOTHER workspace (Personal) -> Work IS background.
        Assert.True(TaskbarIdentityHelper.EvaluateWindowBackgroundState(
            isVisible: true, isMinimized: false,
            targetHwnd: workHwnd, foregroundHwnd: 7778,
            foregroundRootHwnd: 7778, foregroundRootOwnerHwnd: 7778,
            foregroundProcessId: personalWebViewPid, currentProcessId: appPid,
            isWindowOwnedProcess: IsWorkWebView));

        // 6. External app window or minimized/hidden -> IS background.
        Assert.True(TaskbarIdentityHelper.EvaluateWindowBackgroundState(
            isVisible: true, isMinimized: false,
            targetHwnd: workHwnd, foregroundHwnd: externalHwnd,
            foregroundRootHwnd: externalHwnd, foregroundRootOwnerHwnd: externalHwnd,
            foregroundProcessId: 9000, currentProcessId: appPid,
            isWindowOwnedProcess: IsWorkWebView));

        Assert.True(TaskbarIdentityHelper.EvaluateWindowBackgroundState(
            isVisible: true, isMinimized: true,
            targetHwnd: workHwnd, foregroundHwnd: workHwnd,
            foregroundRootHwnd: workHwnd, foregroundRootOwnerHwnd: workHwnd,
            foregroundProcessId: appPid, currentProcessId: appPid,
            isWindowOwnedProcess: IsWorkWebView));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }
}
