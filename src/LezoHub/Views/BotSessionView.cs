using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using AntdUI;
using LezoHub.Interop;
using LezoHub.Models;

namespace LezoHub.Views;

internal sealed class BotSessionView : UserControl
{
    private readonly HubAccount _account;
    private readonly Panel _hostPanel = new();
    private readonly Label _status = new();
    private readonly Label _hint = new();
    private readonly AntdUI.Button _start = new();
    private readonly AntdUI.Button _stop = new();
    private readonly System.Windows.Forms.Timer _windowTimer = new() { Interval = 250 };
    private Process _process;
    private IntPtr _botWindow;
    private DateTime _startedAt;
    private bool _timedOut;
    private bool _stopping;

    public string AccountId => _account.Id;
    public bool IsRunning => _process is { HasExited: false };
    public event EventHandler SessionStateChanged;

    public BotSessionView(HubAccount account)
    {
        _account = account;
        BackColor = Color.FromArgb(245, 247, 251);
        Dock = DockStyle.Fill;
        BuildLayout();
        _windowTimer.Tick += CheckBotWindow;
        _hostPanel.Resize += (_, _) => ResizeBotWindow();
    }

    private void BuildLayout()
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 92,
            BackColor = Color.White,
            Padding = new Padding(22, 14, 22, 12)
        };
        Controls.Add(toolbar);

        var name = new Label
        {
            Text = _account.Name,
            Font = new Font("Segoe UI Semibold", 15f),
            ForeColor = Color.FromArgb(29, 42, 67),
            Location = new Point(22, 13),
            AutoSize = true
        };
        var details = new Label
        {
            Text = $"Profile: {_account.Profile}" + (string.IsNullOrWhiteSpace(_account.Character) ? "" : $"   ·   Character: {_account.Character}"),
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(116, 128, 148),
            Location = new Point(23, 45),
            AutoSize = true
        };
        _status.Text = "Not running";
        _status.Font = new Font("Segoe UI", 9f);
        _status.ForeColor = Color.FromArgb(116, 128, 148);
        _status.TextAlign = ContentAlignment.MiddleRight;
        _status.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _status.Location = new Point(620, 20);
        _status.Size = new Size(170, 26);

        _start.Text = "Launch bot";
        _start.Type = TTypeMini.Primary;
        _start.Size = new Size(118, 36);
        _start.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _start.Location = new Point(806, 16);
        _start.Click += (_, _) => StartBot();

        _stop.Text = "Stop";
        _stop.Size = new Size(74, 36);
        _stop.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _stop.Location = new Point(932, 16);
        _stop.Enabled = false;
        _stop.Click += (_, _) => RequestStop();

        toolbar.Controls.Add(name);
        toolbar.Controls.Add(details);
        toolbar.Controls.Add(_status);
        toolbar.Controls.Add(_start);
        toolbar.Controls.Add(_stop);
        toolbar.Resize += (_, _) => PositionToolbarControls(toolbar);
        PositionToolbarControls(toolbar);

        _hostPanel.Dock = DockStyle.Fill;
        _hostPanel.Margin = new Padding(18);
        _hostPanel.BackColor = Color.FromArgb(23, 30, 43);
        _hostPanel.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(_hostPanel);

        _hint.Text = "Launch OasisBot to show its full interface in this account tab.";
        _hint.Font = new Font("Segoe UI", 11f);
        _hint.ForeColor = Color.FromArgb(201, 211, 226);
        _hint.TextAlign = ContentAlignment.MiddleCenter;
        _hint.Dock = DockStyle.Fill;
        _hostPanel.Controls.Add(_hint);
        toolbar.BringToFront();
    }

    private void PositionToolbarControls(Panel toolbar)
    {
        int right = toolbar.ClientSize.Width - 22;
        _stop.Location = new Point(right - _stop.Width, 16);
        right -= _stop.Width + 10;
        _start.Location = new Point(right - _start.Width, 16);
        right -= _start.Width + 12;
        _status.Location = new Point(Math.Max(350, right - _status.Width), 20);
    }

    private void StartBot()
    {
        if (IsRunning) return;
        if (!File.Exists(_account.BotExecutable))
        {
            MessageBox.Show(FindForm(), "The configured OasisBot executable could not be found. Edit this account and select the bot executable again.",
                "OasisBot not found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _account.BotExecutable,
                WorkingDirectory = Path.GetDirectoryName(_account.BotExecutable) ?? Environment.CurrentDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Normal
            };
            startInfo.ArgumentList.Add("--profile");
            startInfo.ArgumentList.Add(_account.Profile);
            if (!string.IsNullOrWhiteSpace(_account.Account))
            {
                startInfo.ArgumentList.Add("--account");
                startInfo.ArgumentList.Add(_account.Account);
            }
            if (!string.IsNullOrWhiteSpace(_account.Character))
            {
                startInfo.ArgumentList.Add("--character");
                startInfo.ArgumentList.Add(_account.Character);
            }

            _process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
            _process.Exited += (_, _) =>
            {
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke(new Action(HandleProcessExited));
                }
                catch (InvalidOperationException)
                {
                    // The Hub is already shutting down.
                }
            };
            if (!_process.Start()) throw new InvalidOperationException("Windows did not start OasisBot.");

            _botWindow = IntPtr.Zero;
            _timedOut = false;
            _stopping = false;
            _startedAt = DateTime.UtcNow;
            _hint.Text = "Starting OasisBot…";
            SetStatus("Starting", Color.FromArgb(192, 132, 31));
            _start.Enabled = false;
            _stop.Enabled = true;
            _windowTimer.Start();
            SessionStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _windowTimer.Stop();
            _start.Enabled = true;
            _stop.Enabled = false;
            SetStatus("Launch failed", Color.FromArgb(190, 54, 54));
            MessageBox.Show(FindForm(), ex.Message, "Could not launch OasisBot", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CheckBotWindow(object sender, EventArgs e)
    {
        if (_process == null || _process.HasExited)
        {
            HandleProcessExited();
            return;
        }
        if (_stopping) return;

        _process.Refresh();
        IntPtr mainWindow = _process.MainWindowHandle;
        if (mainWindow != IntPtr.Zero && mainWindow != _botWindow && _hostPanel.IsHandleCreated)
        {
            try
            {
                NativeWindowHost.Attach(mainWindow, _hostPanel.Handle);
                _botWindow = mainWindow;
                _hint.Visible = false;
                SetStatus("Running", Color.FromArgb(32, 143, 93));
                ResizeBotWindow();
                SessionStateChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _windowTimer.Stop();
                _hint.Visible = true;
                _hint.Text = "The bot started, but Windows could not place its window in this tab." + Environment.NewLine + ex.Message;
                SetStatus("Embedding failed", Color.FromArgb(190, 54, 54));
                MessageBox.Show(FindForm(), ex.Message, "Could not embed OasisBot", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        if (!_timedOut && _botWindow == IntPtr.Zero && DateTime.UtcNow - _startedAt > TimeSpan.FromSeconds(60))
        {
            _timedOut = true;
            _hint.Text = "OasisBot is still running, but no main window was detected. You can keep waiting or stop this session.";
            SetStatus("Waiting for window", Color.FromArgb(192, 132, 31));
        }
    }

    private void ResizeBotWindow()
    {
        if (_botWindow != IntPtr.Zero)
            NativeWindowHost.Resize(_botWindow, _hostPanel.ClientSize.Width, _hostPanel.ClientSize.Height);
    }

    public void RequestStop()
    {
        if (_process == null || _process.HasExited)
        {
            HandleProcessExited();
            return;
        }

        SetStatus("Closing…", Color.FromArgb(192, 132, 31));
        _stopping = true;
        if (!_process.CloseMainWindow())
        {
            _stopping = false;
            MessageBox.Show(FindForm(), "The bot window did not accept a close request. Close the bot from its own interface or stop its process from Task Manager.",
                "Bot is still running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            SetStatus("Running", Color.FromArgb(32, 143, 93));
            return;
        }
        _hint.Text = "Closing OasisBot…";
        _hint.Visible = true;
        _botWindow = IntPtr.Zero;
        _windowTimer.Start();
    }

    public void ForceStop()
    {
        try
        {
            if (_process is { HasExited: false })
                _process.Kill(entireProcessTree: false);
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(), ex.Message, "Could not stop OasisBot", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void HandleProcessExited()
    {
        _windowTimer.Stop();
        _botWindow = IntPtr.Zero;
        _stopping = false;
        _hint.Text = "OasisBot is not running. Launch it to open this account tab.";
        _hint.Visible = true;
        _start.Enabled = true;
        _stop.Enabled = false;
        SetStatus("Not running", Color.FromArgb(116, 128, 148));
        SessionStateChanged?.Invoke(this, EventArgs.Empty);
        _process?.Dispose();
        _process = null;
    }

    private void SetStatus(string text, Color color)
    {
        _status.Text = text;
        _status.ForeColor = color;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _windowTimer.Stop();
            _windowTimer.Dispose();
            if (_process is { HasExited: false })
                _process.CloseMainWindow();
            _process?.Dispose();
        }
        base.Dispose(disposing);
    }
}
