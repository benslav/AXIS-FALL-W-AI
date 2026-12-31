using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Private test builds, separate from itch.io releases: builds Windows and Linux into
/// Builds/syncthing-builds/{Windows,Linux}, a folder Syncthing shares with your own devices.
///
/// Both builds are made in a staging folder outside the synced one and swapped in only when both
/// succeeded, so a failed build never reaches a device. Only the Windows and Linux folders are
/// replaced: Syncthing keeps its own marker (.stfolder) next to them.
///
/// From the Editor: Tools > Gravity Portals > Build > Test Build for Syncthing.
/// From a terminal, with the Editor open or closed: Tools/build-syncthing.sh
/// </summary>
public static class SyncthingBuild
{
    const string GameName = "AXIS-FALL";
    const string ChecksumFile = "files.sha256";

    // Set by Tools/build-syncthing.sh, which builds from a copy of the project.
    const string OutputVariable = "AXISFALL_SYNC_DIR";
    const string RepoVariable = "AXISFALL_REPO";

    static readonly (BuildTarget target, string folder, string executable)[] Targets =
    {
        (BuildTarget.StandaloneWindows64, "Windows", GameName + ".exe"),
        (BuildTarget.StandaloneLinux64, "Linux", GameName + ".x86_64"),
    };

    static string OutputFolder => Path.GetFullPath(
        FromEnvironment(OutputVariable) ?? Path.Combine("Builds", "syncthing-builds"));

    [MenuItem("Tools/Gravity Portals/Build/Test Build for Syncthing (Windows + Linux)", priority = 0)]
    public static void Build()
    {
        bool ok = false;
        try
        {
            ok = BuildAndSwap();
        }
        catch (Exception e)
        {
            Debug.LogError($"[Syncthing] Failed: {e}");
        }
        if (!ok) Debug.LogError("[Syncthing] Test build failed; see the errors above.");

        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        else if (ok) EditorUtility.RevealInFinder(OutputFolder);
    }

    static bool BuildAndSwap()
    {
        string output = OutputFolder;
        // Beside the synced folder: same disk, so the swap is a rename, but never synced itself.
        string staging = Path.Combine(Path.GetDirectoryName(output),
            $".syncthing-staging-{System.Diagnostics.Process.GetCurrentProcess().Id}");
        if (Directory.Exists(staging)) Directory.Delete(staging, true);

        // Joining compares versions, so a test build needs its own: it must not get into matches
        // with the release it was branched from.
        string release = PlayerSettings.bundleVersion;
        string version = $"{release}-dev.{DateTime.Now:yyyyMMddHHmm}";
        // Unity only warns when objects lose their scripts, and the game then starts to a black screen.
        int missingScripts = 0;
        void CountMissing(string message, string stack, LogType type)
        {
            if (message.Contains("is missing or no valid script is attached")) missingScripts++;
        }
        Application.logMessageReceived += CountMissing;
        try
        {
            PlayerSettings.bundleVersion = version;
            foreach (var (target, folder, executable) in Targets)
            {
                string dir = Path.Combine(staging, folder);
                if (!GravityPortalsBuild.Run(target, false, dir, executable, out _)) return false;
                if (missingScripts > 0)
                {
                    Debug.LogError($"[Syncthing] {missingScripts} objects are missing their scripts, so this build wouldn't work. " +
                                   "Nothing was replaced.");
                    return false;
                }
                Finish(dir, target, version);
            }
            Swap(staging, output);
        }
        finally
        {
            Application.logMessageReceived -= CountMissing;
            PlayerSettings.bundleVersion = release;
            AssetDatabase.SaveAssets();
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
        Debug.Log($"[Syncthing] v{version} is in {output}");
        return true;
    }

    /// <summary>Drops what shouldn't ship and adds the build info, launcher and checksums.</summary>
    static void Finish(string dir, BuildTarget target, string version)
    {
        foreach (string sub in Directory.GetDirectories(dir))
            if (sub.Contains("DontShip") || sub.Contains("DoNotShip")) Directory.Delete(sub, true);

        string dirty = string.IsNullOrEmpty(Git("status --porcelain -uno")) ? "" : " + uncommitted changes";
        File.WriteAllText(Path.Combine(dir, "BUILD.txt"),
            $"{GameName} v{version}\n{Git("rev-parse --abbrev-ref HEAD")} @ {Git("log -1 --format=\"%h %s\"")}{dirty}\n" +
            $"Built {DateTime.Now:yyyy-MM-dd HH:mm}\n");

        if (target == BuildTarget.StandaloneLinux64)
        {
            // The normal launcher would run the game from inside the synced folder; play.sh replaces it.
            File.Delete(Path.Combine(dir, "run.sh"));
            string launcher = Path.Combine(dir, "play.sh");
            File.WriteAllText(launcher, PlayScript.Replace("\r\n", "\n"));
            if (Application.platform != RuntimePlatform.WindowsEditor)
                Execute("chmod", $"+x \"{launcher}\"", dir);
        }
        WriteChecksums(dir);
    }

    static void WriteChecksums(string dir)
    {
        var lines = new List<string>();
        using (var sha = SHA256.Create())
        {
            foreach (string file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
            {
                using var stream = File.OpenRead(file);
                string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                lines.Add($"{hash}  {file.Substring(dir.Length + 1).Replace('\\', '/')}");
            }
        }
        File.WriteAllText(Path.Combine(dir, ChecksumFile), string.Join("\n", lines) + "\n");
    }

    /// <summary>Puts the new builds in place of the old, or puts every old one back if that fails.</summary>
    static void Swap(string staging, string output)
    {
        Directory.CreateDirectory(output);
        var replaced = new List<(string current, string old)>();
        try
        {
            foreach (var (_, folder, _) in Targets)
            {
                string current = Path.Combine(output, folder);
                string old = Path.Combine(staging, "old-" + folder);
                if (Directory.Exists(current))
                {
                    Directory.Move(current, old);
                    replaced.Add((current, old));
                }
                Directory.Move(Path.Combine(staging, folder), current);
            }
        }
        catch
        {
            foreach (var (current, old) in replaced)
            {
                if (Directory.Exists(current)) Directory.Delete(current, true);
                Directory.Move(old, current);
            }
            throw;
        }
    }

    static string FromEnvironment(string name)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    static string Git(string args)
    {
        try { return Execute("git", args, FromEnvironment(RepoVariable) ?? Path.GetFullPath(".")); }
        catch (System.ComponentModel.Win32Exception) { return "(git not available)"; }
    }

    static string Execute(string program, string args, string workingDirectory)
    {
        var info = new System.Diagnostics.ProcessStartInfo(program, args)
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory,
            StandardOutputEncoding = Encoding.UTF8,
        };
        using var process = System.Diagnostics.Process.Start(info);
        string text = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return text;
    }

    /// <summary>Plays from a checked copy outside the synced folder, so a sync can't change files
    /// under a running game and a half-synced build is never started.</summary>
    const string PlayScript = @"#!/bin/sh
# Starts the newest complete test build. Syncing while you play is safe: the game runs from a copy.
here=$(cd ""$(dirname ""$0"")"" && pwd) || exit 1
store=""${XDG_DATA_HOME:-$HOME/.local/share}/axis-fall-test-builds""
mkdir -p ""$store"" || exit 1

id=$(sha256sum ""$here/files.sha256"" 2>/dev/null | cut -c1-16)
if [ -n ""$id"" ] && [ ! -d ""$store/$id"" ]; then
    new=""$store/.new-$$""
    mkdir ""$new"" && cp ""$here/files.sha256"" ""$new/""
    # Copy only the files this build lists, so anything left over from an older one stays behind.
    if cut -c67- ""$new/files.sha256"" | tar -C ""$here"" -cf - -T - 2>/dev/null | tar -C ""$new"" -xf - 2>/dev/null &&
        (cd ""$new"" && sha256sum --status -c files.sha256) 2>/dev/null; then
        chmod +x ""$new/AXIS-FALL.x86_64""
        mv ""$new"" ""$store/$id""
    else
        rm -rf ""$new""
        echo ""The newest build is still syncing.""
    fi
fi
if [ -n ""$id"" ] && [ -d ""$store/$id"" ]; then touch ""$store/$id""; fi

# Newest first. Keep one older build in case it is still running.
game=$(ls -1t ""$store"" | head -n 1)
if [ -z ""$game"" ]; then
    echo ""No complete build yet. Wait for Syncthing to finish, then try again.""
    exit 1
fi
ls -1t ""$store"" | tail -n +3 | while read -r old; do rm -rf ""${store:?}/$old""; done

cd ""$store/$game"" || exit 1
head -n 2 BUILD.txt
exec ./AXIS-FALL.x86_64 ""$@""
";
}
