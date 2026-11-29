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
            string notifyScriptPath = ResolveHookScriptPath("notify.js");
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

    public static void EnsureCopilotHookRegistered()
    {
        try
        {
            string notifyScriptPath = ResolveHookScriptPath("notify.ps1");
            if (!File.Exists(notifyScriptPath))
            {
                return;
            }

            string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string? copilotHome = Environment.GetEnvironmentVariable("COPILOT_HOME");
            if (string.IsNullOrWhiteSpace(copilotHome))
            {
                copilotHome = Path.Combine(userHome, ".copilot");
            }

            string hooksDir = Path.Combine(copilotHome, "hooks");
            Directory.CreateDirectory(hooksDir);

            string escapedScriptPath = notifyScriptPath.Replace("'", "''", StringComparison.Ordinal);
            string hooksJsonPath = Path.Combine(hooksDir, "bidoof-notify.json");
            var root = new JsonObject
            {
                ["version"] = 1,
                ["hooks"] = new JsonObject
                {
                    ["agentStop"] = new JsonArray(
                        new JsonObject
                        {
                            ["type"] = "command",
                            ["powershell"] = $"& '{escapedScriptPath}'",
                            ["timeoutSec"] = 5
                        })
                }
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            File.WriteAllText(hooksJsonPath, root.ToJsonString(options) + Environment.NewLine);
        }
        catch
        {
            // Do not crash tray app if the Copilot hook cannot be written.
        }
    }

    private static string ResolveHookScriptPath(string scriptName)
    {
        string localPath = Path.Combine(AppContext.BaseDirectory, "hook", scriptName);
        if (File.Exists(localPath))
        {
            return localPath;
        }

        // 2. Fallback: walk up to repo root if running from bin/Debug or bin/Release
        DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 5 && dir is not null; i++)
        {
            string candidate = Path.Combine(dir.FullName, "hook", scriptName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return localPath;
    }
}
