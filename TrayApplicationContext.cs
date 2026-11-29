using System;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Bidoof;

internal sealed class TrayApplicationContext : ApplicationContext
{
    public const string PipeName = "BidoofAgentNotify";
    private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunRegistryValueName = "Bidoof";

    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _onIcon;
    private readonly Icon _offIcon;
    private readonly SoundNotifier _soundNotifier;
    private readonly CancellationTokenSource _cts = new();

    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _startupItem;

    private readonly string _settingsPath;
    private volatile bool _isEnabled;

    public TrayApplicationContext()
    {
        _settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Bidoof",
            "settings.json");

        _isEnabled = LoadEnabledState();
        _soundNotifier = new SoundNotifier();
        _onIcon = TrayIconFactory.CreateIcon(enabled: true);
        _offIcon = TrayIconFactory.CreateIcon(enabled: false);

        _statusItem = new ToolStripMenuItem { Enabled = false };
        _toggleItem = new ToolStripMenuItem();
        _toggleItem.Click += (_, _) => ToggleEnabled();

        var testSoundItem = new ToolStripMenuItem("Test Sound (3s)");
        testSoundItem.Click += (_, _) => _soundNotifier.PlayAsync(ignoreDebounce: true);

        _startupItem = new ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = IsStartupEnabled()
        };
        _startupItem.Click += (_, _) => SetStartupEnabled(_startupItem.Checked);

        var closeItem = new ToolStripMenuItem("Close App");
        closeItem.Click += (_, _) => ExitApplication();

        var menu = new ContextMenuStrip();
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_toggleItem);
        menu.Items.Add(testSoundItem);
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(closeItem);

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = menu,
            Icon = _isEnabled ? _onIcon : _offIcon,
            Text = _isEnabled ? "Bidoof — ON (Agent alerts active)" : "Bidoof — OFF (Muted)",
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => ToggleEnabled();

        UpdateUiState();

        // Register global agent completion hooks for Antigravity and GitHub Copilot.
        HookInstaller.EnsureAntigravityHookRegistered();
        HookInstaller.EnsureCopilotHookRegistered();

        // Start background Named Pipe listener for agent completion signals.
        Task.Run(() => RunPipeServerLoop(_cts.Token));
    }

    private void ToggleEnabled()
    {
        _isEnabled = !_isEnabled;
        SaveEnabledState(_isEnabled);
        UpdateUiState();
    }

    private void UpdateUiState()
    {
        _notifyIcon.Icon = _isEnabled ? _onIcon : _offIcon;
        _notifyIcon.Text = _isEnabled ? "Bidoof — ON (Agent alerts active)" : "Bidoof — OFF (Muted)";
        _statusItem.Text = _isEnabled ? "Status: ON" : "Status: OFF";
        _toggleItem.Text = _isEnabled ? "Turn Off" : "Turn On";
    }

    private async Task RunPipeServerLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    PipeName,
                    PipeDirection.In,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await server.WaitForConnectionAsync(token).ConfigureAwait(false);

                using var reader = new StreamReader(server, Encoding.UTF8, leaveOpen: true);
                string? line = await reader.ReadLineAsync(token).ConfigureAwait(false);

                if (_isEnabled && (string.IsNullOrWhiteSpace(line) || line.StartsWith("NOTIFY", StringComparison.OrdinalIgnoreCase)))
                {
                    _soundNotifier.PlayAsync();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                try
                {
                    await Task.Delay(250, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private bool LoadEnabledState()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(_settingsPath));
                if (doc.RootElement.TryGetProperty("enabled", out var prop) && prop.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    return prop.GetBoolean();
                }
            }
        }
        catch
        {
            // Default to enabled.
        }

        return true;
    }

    private void SaveEnabledState(bool enabled)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(new { enabled });
            File.WriteAllText(_settingsPath, json);
        }
        catch
        {
            // Ignore persistence errors.
        }
    }

    private static bool IsStartupEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: false);
            return key?.GetValue(RunRegistryValueName) is string val && !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    private static void SetStartupEnabled(bool enable)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: true);
            if (key is null)
            {
                return;
            }

            if (enable)
            {
                string exePath = Environment.ProcessPath ?? Application.ExecutablePath;
                key.SetValue(RunRegistryValueName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(RunRegistryValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Ignore registry errors.
        }
    }

    private void ExitApplication()
    {
        _cts.Cancel();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _onIcon.Dispose();
        _offIcon.Dispose();
        _soundNotifier.Dispose();
        _cts.Dispose();
        ExitThread();
    }
}
