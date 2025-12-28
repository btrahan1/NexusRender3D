using System;
using System.Drawing;
using System.Windows.Forms;
using NexusRender3D.Main.Core;

namespace NexusRender3D.Main.Panes
{
    public class DiscoveryPane : UserControl
    {
        private TextBox _txtLog;
        private TextBox _txtPrompt;
        private Button _btnSend;

        public event Action<string> PromptSent;

        public DiscoveryPane()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = NexusStyles.BackColor;
            InitializePane();
        }

        private void InitializePane()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));

            // Log Area
            _txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                BackColor = NexusStyles.CardColor,
                ForeColor = NexusStyles.WhiteText,
                BorderStyle = BorderStyle.None,
                Font = NexusStyles.PromptFont,
                ScrollBars = ScrollBars.Vertical
            };

            // Prompt Area
            var promptContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
            
            _txtPrompt = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                BackColor = NexusStyles.CardColor,
                ForeColor = NexusStyles.WhiteText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = NexusStyles.MainFont,
                PlaceholderText = "Describe a 3D scene piece..."
            };

            _txtPrompt.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.SuppressKeyPress = true; // Stop Ding sound
                    _btnSend.PerformClick();
                }
            };

            _btnSend = NexusStyles.CreateCommandButton("EXECUTE SCULPT", NexusStyles.AccentIndigo);
            _btnSend.Dock = DockStyle.Bottom;
            _btnSend.Click += (s, e) => {
                if (string.IsNullOrWhiteSpace(_txtPrompt.Text)) return;
                PromptSent?.Invoke(_txtPrompt.Text);
                AppendLog("User", _txtPrompt.Text);
                _txtPrompt.Clear();
            };

            promptContainer.Controls.Add(_txtPrompt);
            promptContainer.Controls.Add(_btnSend);

            layout.Controls.Add(_txtLog, 0, 0);
            layout.Controls.Add(promptContainer, 0, 1);

            this.Controls.Add(layout);
        }

        public void AppendLog(string sender, string message)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => AppendLog(sender, message)));
                return;
            }
            _txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {sender.ToUpper()}: {message}{Environment.NewLine}");
            _txtLog.SelectionStart = _txtLog.Text.Length;
            _txtLog.ScrollToCaret();
        }
    }
}
