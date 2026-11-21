using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bidoof;

internal static class HookInstaller
{
    private const string HookName = "bidoof-notify";

    public static void EnsureAntigravityHookRegistered()
    {
        try
        {
            string notifyScriptPath = ResolveNotifyScriptPath();
            if (string.IsNullOrWhiteSpace(notifyScriptPath) || !File.Exists(notifyScriptPath))
            {
                return;
            }

            string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string configDir = Path.Combine(userHome, ".gemini", "config");
            Directory.CreateDirectory(configDir);

            string hooksJsonPath = Path.Combine(configDir, "hooks.json");
            JsonObject root;

            if (File.Exists(hooksJsonPath))
            {
                string existingText = File.ReadAllText(hooksJsonPath);
                root = JsonNode.Parse(existingText) as JsonObject ?? new JsonObject();
            }
            else
            {
                root = new JsonObject();
            }

            string command = $"node \"{notifyScriptPath}\"";

            var stopHandler = new JsonObject
            {
                ["type"] = "command",
                ["command"] = command,
                ["timeout"] = 5
            };

            var hookEntry = new JsonObject
            {
                ["enabled"] = true,
                ["Stop"] = new JsonArray(stopHandler)
            };

            root[HookName] = hookEntry;

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            File.WriteAllText(hooksJsonPath, root.ToJsonString(options) + Environment.NewLine);
        }
        catch
        {
            // Do not crash tray app if hooks.json cannot be written.
        }
    }

    private static string ResolveNotifyScriptPath()
    {
        // 1. Prefer hook/notify.js right next to Bidoof.exe
        string localPath = Path.Combine(AppContext.BaseDirectory, "hook", "notify.js");
        if (File.Exists(localPath))
        {
            return localPath;
        }

        // 2. Fallback: walk up to repo root if running from bin/Debug or bin/Release
        DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 5 && dir is not null; i++)
        {
            string candidate = Path.Combine(dir.FullName, "hook", "notify.js");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return localPath;
    }
}
