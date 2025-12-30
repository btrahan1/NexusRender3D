using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using NexusRender3D.Main.Core;

namespace NexusRender3D.Main.Panes
{
    public class SourceCodePane : UserControl
    {
        private SplitContainer _split;
        private TreeView _tree;
        private RichTextBox _editor;
        private Button _btnOpen;
        private Button _btnCopy;
        private Label _lblPath;

        public SourceCodePane()
        {
            this.BackColor = NexusStyles.BackColor;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            // Top Bar
            var topPanel = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(5) };
            
            _btnOpen = new Button 
            { 
                Text = "OPEN PROJECT", 
                Dock = DockStyle.Left, 
                Width = 120, 
                FlatStyle = FlatStyle.Flat, 
                ForeColor = NexusStyles.AccentAmber,
                BackColor = NexusStyles.CardColor
            };
            _btnOpen.Click += (s, e) => OpenDirectory();

            _btnCopy = new Button
            {
                Text = "COPY TO BUFFER",
                Dock = DockStyle.Right,
                Width = 120,
                FlatStyle = FlatStyle.Flat,
                ForeColor = NexusStyles.AccentEmerald,
                BackColor = NexusStyles.CardColor
            };
            _btnCopy.Click += (s, e) => CopyContent();

            _lblPath = new Label
            {
                Text = "No Folder Selected",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.Gray,
                Padding = new Padding(10, 0, 0, 0)
            };

            topPanel.Controls.Add(_lblPath);
            topPanel.Controls.Add(_btnOpen);
            topPanel.Controls.Add(_btnCopy);

            // Main Split
            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 250,
                SplitterWidth = 4,
                BackColor = NexusStyles.BorderColor
            };

            // Tree View (Left)
            _tree = new TreeView
            {
                Dock = DockStyle.Fill,
                BackColor = NexusStyles.CardColor,
                ForeColor = NexusStyles.WhiteText,
                BorderStyle = BorderStyle.None,
                FullRowSelect = true,
                ShowLines = true,
                ShowPlusMinus = true
            };
            _tree.NodeMouseClick += (s, e) => LoadFile(e.Node);

            // Editor (Right)
            _editor = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.LightGray,
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 10),
                ReadOnly = true
            };

            _split.Panel1.Controls.Add(_tree);
            _split.Panel2.Controls.Add(_editor);

            this.Controls.Add(_split);
            this.Controls.Add(topPanel);
        }

        private void OpenDirectory()
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Select Source Project Root";
                fbd.UseDescriptionForTitle = true;
                
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    LoadTree(fbd.SelectedPath);
                }
            }
        }

        private void LoadTree(string path)
        {
            _lblPath.Text = path;
            _tree.Nodes.Clear();
            var root = new TreeNode(Path.GetFileName(path)) { Tag = path };
            _tree.Nodes.Add(root);
            
            PopulateTree(path, root);
            root.Expand();
        }

        private void PopulateTree(string dir, TreeNode node)
        {
            try
            {
                var dirInfo = new DirectoryInfo(dir);
                
                // Dirs
                foreach (var d in dirInfo.GetDirectories())
                {
                    if (IsIgnored(d.Name)) continue;
                    var t = new TreeNode(d.Name) { Tag = d.FullName, ImageIndex = 0 }; // 0=Folder
                    node.Nodes.Add(t);
                    PopulateTree(d.FullName, t); // Recurse
                }

                // Files
                foreach (var f in dirInfo.GetFiles())
                {
                    var t = new TreeNode(f.Name) { Tag = f.FullName, ImageIndex = 1 }; // 1=File
                    node.Nodes.Add(t);
                }
            }
            catch (UnauthorizedAccessException) { }
        }

        private bool IsIgnored(string name)
        {
            var lower = name.ToLower();
            return lower == "bin" || lower == "obj" || lower == ".git" || lower == ".vs" || lower == "packages"; 
        }

        private void LoadFile(TreeNode node)
        {
            string path = node.Tag as string;
            if (File.Exists(path))
            {
                try 
                {
                    _editor.Text = File.ReadAllText(path);
                    // Simple Syntax Highlighting (Keywords only)
                    HighlightKeywords(); 
                }
                catch { _editor.Text = "// Error reading file"; }
            }
        }

        private void CopyContent()
        {
            if (!string.IsNullOrEmpty(_editor.Text))
            {
                Clipboard.SetText(_editor.Text);
                MessageBox.Show("Source code copied to clipboard.", "NexusRender3D", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void HighlightKeywords()
        {
            // Basic syntax highlighting for C#
            string[] keywords = { "public", "private", "protected", "class", "void", "string", "int", "bool", "using", "namespace", "var", "new", "return", "if", "else", "usercontrol" };
            
            foreach (var word in keywords)
            {
                int index = 0;
                while (index < _editor.TextLength)
                {
                    int start = _editor.Find(word, index, RichTextBoxFinds.WholeWord);
                    if (start == -1) break;
                    
                    _editor.SelectionStart = start;
                    _editor.SelectionLength = word.Length;
                    _editor.SelectionColor = Color.CornflowerBlue;
                    
                    index = start + word.Length;
                }
            }
            // Reset
            _editor.SelectionStart = 0;
            _editor.SelectionLength = 0;
            _editor.SelectionColor = Color.LightGray;
        }
    }
}
