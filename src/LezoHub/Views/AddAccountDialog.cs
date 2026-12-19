using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using AntdUI;
using LezoHub.Models;

namespace LezoHub.Views;

internal sealed class AddAccountDialog : Form
{
    private readonly TextBox _name = new();
    private readonly TextBox _executable = new();
    private readonly TextBox _profile = new();
    private readonly TextBox _account = new();
    private readonly TextBox _character = new();

    public HubAccount Account { get; private set; }

    public AddAccountDialog()
    {
        Text = "Add bot account";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(560, 390);
        BackColor = Color.FromArgb(248, 250, 252);
        Font = new Font("Segoe UI", 9.5f);

        var heading = new Label
        {
            Text = "Add an OasisBot session",
            Font = new Font("Segoe UI Semibold", 16f),
            ForeColor = Color.FromArgb(23, 37, 61),
            Location = new Point(26, 20),
            AutoSize = true
        };
        Controls.Add(heading);

        AddField("Tab name", _name, 72, "e.g. Main character");
        AddField("OasisBot executable", _executable, 126, "Select the bot .exe");
        AddField("Bot profile", _profile, 180, "Default");
        AddField("Account (optional)", _account, 234, "");
        AddField("Character (optional)", _character, 288, "");

        var browse = new AntdUI.Button
        {
            Text = "Browse…",
            Location = new Point(442, 144),
            Size = new Size(92, 34),
            Type = TTypeMini.Default
        };
        browse.Click += (_, _) => BrowseExecutable();
        Controls.Add(browse);
        _executable.Width = 250;

        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(338, 340),
            Size = new Size(92, 32),
            FlatStyle = FlatStyle.Flat
        };
        var save = new AntdUI.Button
        {
            Text = "Add account",
            Location = new Point(438, 340),
            Size = new Size(96, 32),
            Type = TTypeMini.Primary
        };
        save.Click += (_, _) => SaveAccount();
        Controls.Add(cancel);
        Controls.Add(save);
        CancelButton = cancel;
    }

    private void AddField(string label, TextBox box, int top, string placeholder)
    {
        Controls.Add(new Label
        {
            Text = label,
            Location = new Point(28, top),
            Size = new Size(145, 24),
            ForeColor = Color.FromArgb(73, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft
        });
        box.Location = new Point(178, top - 2);
        box.Size = new Size(356, 28);
        box.PlaceholderText = placeholder;
        box.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(box);
    }

    private void BrowseExecutable()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Choose OasisBot.exe",
            Filter = "OasisBot executable|OasisBot.exe;*.exe|All executables|*.exe",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _executable.Text = dialog.FileName;
            if (string.IsNullOrWhiteSpace(_name.Text)) _name.Text = Path.GetFileName(Path.GetDirectoryName(dialog.FileName));
        }
    }

    private void SaveAccount()
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show(this, "Enter a name for this tab.", "Account name required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _name.Focus();
            return;
        }
        if (!File.Exists(_executable.Text))
        {
            MessageBox.Show(this, "Choose a valid OasisBot executable.", "Bot executable required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (string.IsNullOrWhiteSpace(_profile.Text)) _profile.Text = "Default";

        Account = new HubAccount
        {
            Name = _name.Text.Trim(),
            BotExecutable = _executable.Text.Trim(),
            Profile = _profile.Text.Trim(),
            Account = _account.Text.Trim(),
            Character = _character.Text.Trim()
        };
        DialogResult = DialogResult.OK;
        Close();
    }
}
