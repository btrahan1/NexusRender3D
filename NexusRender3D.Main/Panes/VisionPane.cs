using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using NexusRender3D.Main.Core;

namespace NexusRender3D.Main.Panes
{
    public class VisionPane : UserControl
    {
        private PictureBox _picBox;
        private ComboBox _cmbCategory;
        private Button _btnScan;
        private Button _btnPaste;
        private Label _lblStatus;

        public event Action<Bitmap, string> VisionScanRequested;

        public VisionPane()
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
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(10)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Header/Tools
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Image Area
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80)); // Controls

            // 1. Tool Header
            var header = new Panel { Dock = DockStyle.Fill };
            _cmbCategory = new ComboBox
            {
                Dock = DockStyle.Left,
                Width = 150,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = NexusStyles.CardColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            _cmbCategory.Items.AddRange(new object[] { "Sports Car", "Tank", "Airplane", "Humanoid", "Sci-Fi Building", "Robot" });
            _cmbCategory.SelectedIndex = 0;

            _btnPaste = new Button
            {
                Text = "PASTE FROM CLIPBOARD",
                Dock = DockStyle.Right,
                Width = 180,
                FlatStyle = FlatStyle.Flat,
                BackColor = NexusStyles.AccentIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnPaste.FlatAppearance.BorderSize = 0;
            _btnPaste.Click += (s, e) => PasteFromClipboard();

            header.Controls.Add(_cmbCategory);
            header.Controls.Add(_btnPaste);

            // 2. Image Area
            _picBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(20, 20, 25),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(5)
            };

            // 3. Footer / Controls
            var footer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
            
            _lblStatus = new Label
            {
                Text = "READY TO SCAN // PASTE IMAGE TO START",
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8, FontStyle.Italic),
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 20
            };

            _btnScan = new Button
            {
                Text = "[SCAN & ASSEMBLE 3D BLUEPRINT]",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = NexusStyles.AccentEmerald,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Height = 50,
                Cursor = Cursors.Hand,
                Enabled = false
            };
            _btnScan.FlatAppearance.BorderSize = 0;
            _btnScan.Click += (s, e) => {
                if (_picBox.Image != null)
                {
                    VisionScanRequested?.Invoke((Bitmap)_picBox.Image, _cmbCategory.SelectedItem.ToString());
                }
            };

            footer.Controls.Add(_btnScan);
            footer.Controls.Add(_lblStatus);

            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(_picBox, 0, 1);
            layout.Controls.Add(footer, 0, 2);

            this.Controls.Add(layout);

            // Enable Ctrl+V
            this.KeyDown += (s, e) => {
                if (e.Control && e.KeyCode == Keys.V) PasteFromClipboard();
            };
        }

        private void PasteFromClipboard()
        {
            if (Clipboard.ContainsImage())
            {
                var img = Clipboard.GetImage();
                _picBox.Image = img;
                _btnScan.Enabled = true;
                _lblStatus.Text = $"IMAGE LOADED // CATEGORY: {_cmbCategory.SelectedItem}";
                _lblStatus.ForeColor = NexusStyles.AccentEmerald;
            }
            else
            {
                MessageBox.Show("No image found in clipboard!", "Vision Lab", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void SetStatus(string msg, Color color)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => SetStatus(msg, color)));
                return;
            }
            _lblStatus.Text = msg;
            _lblStatus.ForeColor = color;
        }
    }
}
