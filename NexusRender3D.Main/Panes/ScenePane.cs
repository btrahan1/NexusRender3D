using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using NexusRender3D.Main.Core;

namespace NexusRender3D.Main.Panes
{
    public class ScenePane : UserControl
    {
        private WebView2 _webView;
        private bool _isInitialized = false;
        private string _lastJson = "";
        public event EventHandler<string> LogMessage;

        public ScenePane()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = NexusStyles.BackColor;
            InitializeComponent();
            InitializeWebView();
        }

        private void InitializeComponent()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 35,
                BackColor = NexusStyles.CardColor,
                Padding = new Padding(5)
            };

            var btnClear = new Button
            {
                Text = "[CLEAR SCENE]",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(180, 50, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Width = 120,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnClear.FlatAppearance.BorderSize = 0;
            btnClear.Click += async (s, e) => {
                if (_isInitialized) await _webView.ExecuteScriptAsync("NexusBridge.clear()");
            };

            var btnExport = new Button
            {
                Text = "[EXPORT]",
                FlatStyle = FlatStyle.Flat,
                BackColor = NexusStyles.AccentEmerald,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Width = 80,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnExport.FlatAppearance.BorderSize = 0;
            btnExport.Click += (s, e) => ExportAsset();

            var btnLoad = new Button
            {
                Text = "[LOAD]",
                FlatStyle = FlatStyle.Flat,
                BackColor = NexusStyles.AccentCyan,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Width = 80,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnLoad.FlatAppearance.BorderSize = 0;
            btnLoad.Click += (s, e) => LoadAsset();

            var lblInfo = new Label
            {
                Text = "ZEN VIEWPORT // ASSEMBLY ENGINE",
                ForeColor = NexusStyles.AccentEmerald,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            // Exposure Slider
            var trackBarParams = new Panel { Dock = DockStyle.Right, Width = 150, Padding = new Padding(5, 0, 5, 0) };
            var lblExp = new Label { Text = "EXP", Dock = DockStyle.Left, Width = 30, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8) };
            var trackBar = new TrackBar { Dock = DockStyle.Fill, Minimum = 10, Maximum = 50, Value = 20, TickStyle = TickStyle.None };
            trackBar.ValueChanged += async (s, e) => {
                if (_isInitialized) 
                {
                    float factor = trackBar.Value / 20.0f;
                    await _webView.ExecuteScriptAsync($"NexusBridge.setExposure('{factor}')");
                }
            };
            trackBarParams.Controls.Add(trackBar);
            trackBarParams.Controls.Add(lblExp);

            var btnPaste = new Button
            {
                Text = "[PASTE JSON]",
                FlatStyle = FlatStyle.Flat,
                BackColor = NexusStyles.AccentAmber,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Width = 100,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnPaste.FlatAppearance.BorderSize = 0;
            btnPaste.Click += (s, e) => {
                if (!_isInitialized) return;
                try {
                    string text = Clipboard.GetText();
                    if (string.IsNullOrWhiteSpace(text)) return;
                    text = text.Trim();
                    if (text.StartsWith("{") || text.StartsWith("[")) {
                         ExecuteCommand(text);
                         LogMessage?.Invoke(this, "Executed Blueprint from Clipboard.");
                    } else {
                        MessageBox.Show("Clipboard does not contain valid JSON (must start with { or [).", "Invalid Format", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                } catch (Exception ex) {
                    MessageBox.Show($"Paste Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            // Post-Process Toggles
            var chkBloom = new CheckBox 
            { 
                Text = "BLOOM", 
                Dock = DockStyle.Right, 
                ForeColor = Color.White, 
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Width = 70,
                Padding = new Padding(5,0,0,0)
            };
            chkBloom.CheckedChanged += async (s, e) => {
                if (_isInitialized) await _webView.ExecuteScriptAsync($"NexusBridge.world({{ bloom: {chkBloom.Checked.ToString().ToLower()} }})");
            };

            var chkEdges = new CheckBox 
            { 
                Text = "EDGES", 
                Dock = DockStyle.Right, 
                ForeColor = Color.White, 
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Width = 70,
                Padding = new Padding(5,0,0,0)
            };
            chkEdges.CheckedChanged += async (s, e) => {
                if (_isInitialized) await _webView.ExecuteScriptAsync($"NexusBridge.world({{ edges: {chkEdges.Checked.ToString().ToLower()} }})");
            };

            header.Controls.Add(lblInfo);
            header.Controls.Add(trackBarParams);
            
            header.Controls.Add(btnPaste);
            header.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 5 });
            
            header.Controls.Add(chkBloom);
            header.Controls.Add(chkEdges);
            header.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 5 });
            
            header.Controls.Add(btnLoad);
            
            // Spacer
            header.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 5 }); 
            
            header.Controls.Add(btnExport);
            header.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 5 }); // Spacer
            header.Controls.Add(btnClear);
            this.Controls.Add(header);
        }

        private async void LoadAsset()
        {
            if (!_isInitialized) return;
            
            using var openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "3D Asset Files|*.glb;*.json|GLB Models (*.glb)|*.glb|JSON Blueprints (*.json)|*.json";
            openFileDialog.Title = "Load 3D Asset";
            openFileDialog.InitialDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Creations");

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try {
                    string ext = Path.GetExtension(openFileDialog.FileName).ToLower();
                    
                    if (ext == ".json")
                    {
                        string jsonContent = File.ReadAllText(openFileDialog.FileName);
                        ExecuteCommand(jsonContent);
                        LogMessage?.Invoke(this, $"Loaded Blueprint: {Path.GetFileName(openFileDialog.FileName)}");
                    }
                    else if (ext == ".glb")
                    {
                        byte[] bytes = File.ReadAllBytes(openFileDialog.FileName);
                        string base64 = Convert.ToBase64String(bytes);
                        await _webView.ExecuteScriptAsync($"NexusBridge.loadGlb('{base64}')");
                        LogMessage?.Invoke(this, $"Loaded Model: {Path.GetFileName(openFileDialog.FileName)}");
                    }
                } catch (Exception ex) {
                     MessageBox.Show($"Load Failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void InitializeWebView()
        {
            _webView = new WebView2 { Dock = DockStyle.Fill };
            this.Controls.Add(_webView);
            _webView.BringToFront();

            await _webView.EnsureCoreWebView2Async();
            
            _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;

            string htmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "viewer.html");
            if (File.Exists(htmlPath))
            {
                _webView.CoreWebView2.Navigate($"file:///{htmlPath.Replace('\\', '/')}");
            }
            else
            {
                string devPath = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "viewer.html");
                if (File.Exists(devPath))
                    _webView.CoreWebView2.Navigate($"file:///{devPath.Replace('\\', '/')}");
            }
            
            _isInitialized = true;
        }

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string json = e.WebMessageAsJson;
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("type", out var typeProp))
                {
                    string type = typeProp.GetString();
                    if (type == "EXPORT_GLB")
                    {
                        string filename = root.GetProperty("filename").GetString();
                        string base64 = root.GetProperty("data").GetString();
                        SaveAsset(filename, base64);
                    }
                    else if (type == "LOG")
                    {
                        LogMessage?.Invoke(this, root.GetProperty("message").GetString());
                    }
                }
                else
                {
                    // Legacy string message
                    LogMessage?.Invoke(this, e.TryGetWebMessageAsString());
                }
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, "[ScenePane] Message Error: " + ex.Message);
            }
        }

        private void SaveAsset(string name, string base64)
        {
            try
            {
                string creationsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Creations");
                if (!Directory.Exists(creationsDir)) Directory.CreateDirectory(creationsDir);

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string glbPath = Path.Combine(creationsDir, $"{name}_{timestamp}.glb");
                string jsonPath = Path.Combine(creationsDir, $"{name}_{timestamp}.json");

                // Save GLB
                byte[] bytes = Convert.FromBase64String(base64);
                File.WriteAllBytes(glbPath, bytes);

                // Save JSON
                if (!string.IsNullOrEmpty(_lastJson))
                {
                    File.WriteAllText(jsonPath, _lastJson);
                }

                LogMessage?.Invoke(this, $"SUCCESS: Asset exported to {glbPath}");
                MessageBox.Show($"Asset Exported Successfully!\n\nLocation: {creationsDir}", "Export Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"ERROR: Export failed: {ex.Message}");
                MessageBox.Show($"Export Failed: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExportAsset()
        {
            if (!_isInitialized) return;
            
            string defaultName = "Creation";
            try {
                using var doc = JsonDocument.Parse(_lastJson);
                if (doc.RootElement.TryGetProperty("Name", out var nameProp))
                    defaultName = nameProp.GetString();
                else if (doc.RootElement.TryGetProperty("name", out var nameProp2))
                    defaultName = nameProp2.GetString();
            } catch {}

            await _webView.ExecuteScriptAsync($"NexusBridge.exportGlb('{defaultName}')");
        }

        public async void ExecuteCommand(string jsonAction)
        {
            _lastJson = jsonAction; // Store for export
            if (!_isInitialized) return;

            // Handle nested arrays, single commands, and Model Recipes (Parts)
            string script = $@"(function() {{
                try {{
                    const data = {jsonAction};
                    console.log('ScenePane: Processing Blueprint', data);
                    
                    const processItem = (item) => {{
                        if (Array.isArray(item)) {{
                            item.forEach(processItem);
                        }} else if (item.Parts || item.parts) {{
                            const parts = item.Parts || item.parts;
                            parts.forEach(p => NexusBridge.spawn({{ action: 'spawn', ...p }}));
                        }} else {{
                            const action = (item.action || 'spawn').toLowerCase();
                            if (action === 'spawn') {{
                                NexusBridge.spawn(item);
                            }} else if (action === 'clear') {{
                                NexusBridge.clear();
                            }} else if (action === 'world') {{
                                NexusBridge.world(item);
                            }}
                        }}
                    }};

                    processItem(data);
                    
                    // Auto-Grounding Phase
                    setTimeout(() => NexusBridge.normalizeScene(), 100);

                }} catch (e) {{
                    console.error('BRIDGE_ERROR:', e);
                    window.chrome.webview.postMessage({{ type: 'LOG', message: '[ScenePane] Bridge Error: ' + e.message }});
                }}
            }})();";

            await _webView.ExecuteScriptAsync(script);
        }
    }
}
