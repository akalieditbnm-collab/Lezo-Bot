using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AntdUI;
using LezoHub.Models;
using LezoHub.Services;
using LezoHub.Views;

namespace LezoHub;

internal sealed class MainForm : Form
{
    private readonly AccountStore _store = new();
    private readonly List<HubAccount> _accounts = new();
    private readonly Dictionary<string, BotSessionView> _sessions = new();
    private readonly TabControl _tabs = new();
    private readonly Panel _emptyState = new();
    private readonly Label _sessionCount = new();
    private bool _closing;

    public MainForm()
    {
        Text = "Lezo Hub";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 680);
        ClientSize = new Size(1280, 820);
        BackColor = Color.FromArgb(245, 247, 251);
        Font = new Font("Segoe UI", 9.5f);

        BuildLayout();
        LoadAccounts();
        FormClosing += HandleFormClosing;
    }

    private void BuildLayout()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 82,
            BackColor = Color.White,
            Padding = new Padding(28, 14, 28, 12)
        };
        Controls.Add(header);

        var brand = new Label
        {
            Text = "LEZO  /  HUB",
            Font = new Font("Segoe UI Semibold", 17f),
            ForeColor = Color.FromArgb(28, 42, 66),
            Location = new Point(26, 12),
            AutoSize = true
        };
        var subtitle = new Label
        {
            Text = "Your OasisBot sessions, together.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(119, 132, 153),
            Location = new Point(28, 46),
            AutoSize = true
        };
        _sessionCount.Text = "0 sessions";
        _sessionCount.Font = new Font("Segoe UI", 9f);
        _sessionCount.ForeColor = Color.FromArgb(100, 115, 137);
        _sessionCount.TextAlign = ContentAlignment.MiddleRight;
        _sessionCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _sessionCount.Size = new Size(130, 34);

        var removeButton = new AntdUI.Button
        {
            Text = "Remove",
            Size = new Size(88, 38),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        removeButton.Click += (_, _) => RemoveSelectedAccount();
        var addButton = new AntdUI.Button
        {
            Text = "＋  Add account",
            Type = TTypeMini.Primary,
            Size = new Size(148, 38),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        addButton.Click += (_, _) => AddAccount();
        header.Controls.Add(brand);
        header.Controls.Add(subtitle);
        header.Controls.Add(_sessionCount);
        header.Controls.Add(removeButton);
        header.Controls.Add(addButton);
        header.Resize += (_, _) =>
        {
            addButton.Location = new Point(header.ClientSize.Width - addButton.Width - 26, 21);
            removeButton.Location = new Point(addButton.Left - removeButton.Width - 10, 21);
            _sessionCount.Location = new Point(removeButton.Left - _sessionCount.Width - 18, 23);
        };
        addButton.Location = new Point(header.ClientSize.Width - addButton.Width - 26, 21);
        removeButton.Location = new Point(addButton.Left - removeButton.Width - 10, 21);
        _sessionCount.Location = new Point(removeButton.Left - _sessionCount.Width - 18, 23);

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18, 14, 18, 18),
            BackColor = Color.FromArgb(245, 247, 251)
        };
        Controls.Add(content);
        content.BringToFront();
        header.BringToFront();

        _tabs.Dock = DockStyle.Fill;
        _tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
        _tabs.ItemSize = new Size(190, 42);
        _tabs.SizeMode = TabSizeMode.Fixed;
        _tabs.Padding = new Point(18, 6);
        _tabs.DrawItem += DrawAccountTab;
        _tabs.SelectedIndexChanged += (_, _) => UpdateSessionCount();
        content.Controls.Add(_tabs);

        BuildEmptyState();
        content.Controls.Add(_emptyState);
        _emptyState.BringToFront();
    }

    private void BuildEmptyState()
    {
        _emptyState.Dock = DockStyle.Fill;
        _emptyState.BackColor = Color.White;
        _emptyState.Visible = false;

        var icon = new Label
        {
            Text = "◎",
            Font = new Font("Segoe UI Light", 48f),
            ForeColor = Color.FromArgb(91, 125, 183),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 100
        };
        var title = new Label
        {
            Text = "Your bot sessions live here",
            Font = new Font("Segoe UI Semibold", 20f),
            ForeColor = Color.FromArgb(32, 46, 70),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 46
        };
        var detail = new Label
        {
            Text = "Add an OasisBot profile to open its full interface inside a Hub tab.",
            Font = new Font("Segoe UI", 10f),
            ForeColor = Color.FromArgb(113, 126, 146),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 34
        };
        _emptyState.Controls.Add(detail);
        _emptyState.Controls.Add(title);
        _emptyState.Controls.Add(icon);
    }

    private void LoadAccounts()
    {
        try
        {
            _accounts.AddRange(_store.Load());
            foreach (HubAccount account in _accounts)
                AddAccountTab(account);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not load accounts", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        UpdateEmptyState();
    }

    private void AddAccount()
    {
        using var dialog = new AddAccountDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Account == null) return;

        bool profileAlreadyUsed = _accounts.Any(existing =>
            string.Equals(System.IO.Path.GetFullPath(existing.BotExecutable),
                System.IO.Path.GetFullPath(dialog.Account.BotExecutable), StringComparison.OrdinalIgnoreCase)
            && string.Equals(existing.Profile, dialog.Account.Profile, StringComparison.OrdinalIgnoreCase));
        if (profileAlreadyUsed)
        {
            MessageBox.Show(this,
                "This OasisBot installation already has a tab using that profile. Use a separate profile for each concurrent session to avoid shared configuration files.",
                "Profile already in use", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _accounts.Add(dialog.Account);
        try
        {
            SaveAccounts();
            AddAccountTab(dialog.Account);
            UpdateEmptyState();
        }
        catch (Exception ex)
        {
            _accounts.Remove(dialog.Account);
            MessageBox.Show(this, ex.Message, "Could not save account", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RemoveSelectedAccount()
    {
        if (_tabs.SelectedTab == null) return;
        BotSessionView session = _tabs.SelectedTab.Controls.OfType<BotSessionView>().FirstOrDefault();
        if (session == null) return;
        string accountId = session.AccountId;
        if (session.IsRunning)
        {
            MessageBox.Show(this, "Stop this OasisBot session before removing its account tab.",
                "Session is running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        HubAccount account = _accounts.FirstOrDefault(item => item.Id == accountId);
        if (account == null) return;
        if (MessageBox.Show(this, $"Remove the '{account.Name}' tab from the Hub?",
                "Remove account", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        List<HubAccount> remainingAccounts = _accounts.Where(item => item.Id != accountId).ToList();
        try
        {
            _store.Save(remainingAccounts);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not remove account", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        TabPage page = _tabs.SelectedTab;
        _sessions.Remove(accountId);
        _accounts.Remove(account);
        session.Dispose();
        _tabs.TabPages.Remove(page);
        UpdateEmptyState();
    }

    private void AddAccountTab(HubAccount account)
    {
        var page = new TabPage(account.Name)
        {
            BackColor = Color.FromArgb(245, 247, 251),
            Padding = new Padding(0)
        };
        var session = new BotSessionView(account);
        session.SessionStateChanged += (_, _) => UpdateSessionCount();
        page.Controls.Add(session);
        _tabs.TabPages.Add(page);
        _sessions[account.Id] = session;
        _tabs.SelectedTab = page;
        UpdateSessionCount();
    }

    private void DrawAccountTab(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _tabs.TabPages.Count) return;
        bool selected = e.Index == _tabs.SelectedIndex;
        Rectangle bounds = e.Bounds;
        bounds.Inflate(-3, -3);
        using var background = new SolidBrush(selected ? Color.FromArgb(232, 240, 253) : Color.White);
        using var border = new Pen(selected ? Color.FromArgb(94, 133, 197) : Color.FromArgb(226, 231, 239));
        using var path = RoundedRectangle(bounds, 8);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.FillPath(background, path);
        e.Graphics.DrawPath(border, path);

        string label = _tabs.TabPages[e.Index].Text;
        TextRenderer.DrawText(e.Graphics, label, new Font("Segoe UI Semibold", 9.25f),
            bounds, selected ? Color.FromArgb(38, 79, 139) : Color.FromArgb(82, 96, 118),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void UpdateEmptyState()
    {
        bool empty = _tabs.TabPages.Count == 0;
        _emptyState.Visible = empty;
        _emptyState.BringToFront();
        _tabs.Visible = !empty;
        UpdateSessionCount();
    }

    private void UpdateSessionCount()
    {
        int running = _sessions.Values.Count(session => session.IsRunning);
        _sessionCount.Text = $"{_sessions.Count} account{(_sessions.Count == 1 ? "" : "s")}  ·  {running} running";
    }

    private void SaveAccounts() => _store.Save(_accounts);

    private async void HandleFormClosing(object sender, FormClosingEventArgs e)
    {
        if (_closing) return;
        var running = _sessions.Values.Where(session => session.IsRunning).ToList();
        if (running.Count == 0) return;

        e.Cancel = true;
        var answer = MessageBox.Show(this,
            $"{running.Count} bot session(s) are running. Ask OasisBot to close, then exit the Hub?",
            "Sessions are running", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        _closing = true;
        foreach (BotSessionView session in running) session.RequestStop();

        for (int attempt = 0; attempt < 50 && running.Any(session => session.IsRunning); attempt++)
            await System.Threading.Tasks.Task.Delay(100);

        var stillRunning = running.Where(session => session.IsRunning).ToList();
        if (stillRunning.Count > 0)
        {
            var force = MessageBox.Show(this,
                $"{stillRunning.Count} OasisBot process(es) did not close. Force-close only those bot processes? Any separate game client may remain open.",
                "Bot is still running", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (force != DialogResult.Yes)
            {
                _closing = false;
                return;
            }

            foreach (BotSessionView session in stillRunning) session.ForceStop();
            await System.Threading.Tasks.Task.Delay(500);
            if (stillRunning.Any(session => session.IsRunning))
            {
                _closing = false;
                MessageBox.Show(this, "Some OasisBot processes are still running. Stop them before closing the Hub.",
                    "Could not close all sessions", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        Close();
    }
}
