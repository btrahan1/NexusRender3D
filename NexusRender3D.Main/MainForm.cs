using System;
using System.Drawing;
using System.Windows.Forms;
using NexusRender3D.Main.Core;
using NexusRender3D.Main.Panes;

namespace NexusRender3D.Main
{
    public class MainForm : Form
    {
        private SplitContainer _mainSplit;
        private SplitContainer _rightSplit;
        
        private DiscoveryPane _discoPane;
        private VisionPane _visionPane;
        private EnginePane _enginePane;
        private ScenePane _scenePane;
        private Services.DataNexusService _nexusService;

        public MainForm()
        {
            this.Text = "NexusRender3D // AI World Sculptor";
            this.Size = new Size(1600, 1000);
            this.BackColor = NexusStyles.BackColor;
            this.ForeColor = NexusStyles.WhiteText;
            this.StartPosition = FormStartPosition.CenterScreen;

            _nexusService = new Services.DataNexusService();
            _nexusService.RenderRequested += json => {
                _scenePane.ExecuteCommand(json);
                _discoPane.AppendLog("Render", "Executing 3D Sculpt...");
            };

            InitializeCommandCenter();
            WireEvents();
        }

        private void InitializeCommandCenter()
        {
            _mainSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 350,
                SplitterWidth = 4,
                BackColor = NexusStyles.BorderColor
            };

            _rightSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 450,
                SplitterWidth = 4,
                BackColor = NexusStyles.BorderColor
            };

            // LEFT: Control Center (Discovery + Vision Lab)
            var tabControl = new TabControl { Dock = DockStyle.Fill };
            
            // Tab 1: Discovery
            var tabDiscovery = new TabPage("DISCOVERY") { BackColor = NexusStyles.BackColor };
            var discoveryWrapper = CreatePaneWrapper("DISCOVERY // ORCHESTRATOR", NexusStyles.AccentIndigo);
            _discoPane = new DiscoveryPane { Dock = DockStyle.Fill };
            discoveryWrapper.Controls.Find("ContentPanel", true)[0].Controls.Add(_discoPane);
            tabDiscovery.Controls.Add(discoveryWrapper);
            
            // Tab 2: Vision Lab
            var tabVision = new TabPage("VISION LAB") { BackColor = NexusStyles.BackColor };
            var visionWrapper = CreatePaneWrapper("VISION LAB // BLUEPRINT SCANNER", NexusStyles.AccentCyan);
            _visionPane = new VisionPane { Dock = DockStyle.Fill };
            visionWrapper.Controls.Find("ContentPanel", true)[0].Controls.Add(_visionPane);
            tabVision.Controls.Add(visionWrapper);

            // Tab 3: Source Code
            var tabSource = new TabPage("SOURCE") { BackColor = NexusStyles.BackColor };
            var sourceWrapper = CreatePaneWrapper("SOURCE // PROJECT EXPLORER", NexusStyles.AccentAmber);
            var sourcePane = new SourceCodePane { Dock = DockStyle.Fill };
            sourceWrapper.Controls.Find("ContentPanel", true)[0].Controls.Add(sourcePane);
            tabSource.Controls.Add(sourceWrapper);

            tabControl.TabPages.Add(tabDiscovery);
            tabControl.TabPages.Add(tabVision);
            tabControl.TabPages.Add(tabSource);

            _mainSplit.Panel1.Controls.Add(tabControl);

            // RIGHT TOP: AI Engine
            var engineWrapper = CreatePaneWrapper("AI ENGINE // SCULPTOR", NexusStyles.AccentCyan);
            _enginePane = new EnginePane { Dock = DockStyle.Fill };
            engineWrapper.Controls.Find("ContentPanel", true)[0].Controls.Add(_enginePane);
            _rightSplit.Panel1.Controls.Add(engineWrapper);

            // RIGHT BOTTOM: Zen Scene
            var sceneWrapper = CreatePaneWrapper("ZEN SCENE // VIEWPORT", NexusStyles.AccentEmerald);
            _scenePane = new ScenePane { Dock = DockStyle.Fill };
            sceneWrapper.Controls.Find("ContentPanel", true)[0].Controls.Add(_scenePane);
            _rightSplit.Panel2.Controls.Add(sceneWrapper);

            _mainSplit.Panel2.Controls.Add(_rightSplit);
            this.Controls.Add(_mainSplit);
        }

        private void WireEvents()
        {
            _discoPane.PromptSent += prompt => {
                // DIRECT JSON INJECTION
                if (prompt.Trim().StartsWith("{") || prompt.Trim().StartsWith("["))
                {
                    _discoPane.AppendLog("System", "Direct Blueprint Detected. Executing...");
                    _nexusService.ProcessJson(prompt);
                    return;
                }

                string primer = "## 3D ASSEMBLY SPECIFICATION (HI-FIDELITY)\n" +
                               "You are the LEAD DIRECTOR. Respond ONLY with JSON.\n" +
                               "### SCHEMA: Model Recipe\n" +
                               "{ \"Name\": \"ModelName\", \"Parts\": [ { \"Id\": \"uid\", \"ParentId\": \"optional\", \"Shape\": \"Box|Sphere|Cylinder|Cone|Capsule|Torus\", \"Position\": [x,y,z], \"Rotation\": [pitch,yaw,roll], \"Scale\": [x,y,z], \"ColorHex\": \"#hex\", \"Material\": \"Plastic|Metal|Glass|Leather|Rubber|Glow\", \"Operation\": \"Union|Subtract\" } ] }\n\n" +
                               "### COORDINATES SYSTEM:\n" +
                               "1. Y is UP. Positive Y goes towards the sky. Never rotate the root part (e.g. pelvis) 90 degrees on X/Z unless you want the figure to be horizontal.\n" +
                               "2. Rotation is in DEGREES: [Pitch, Yaw, Roll]. Avoid rotating the hierarchy root significantly.\n" +
                               "3. Scale is [x,y,z]. Primitives are normalized to 1-unit cubes/bounding boxes. 'Capsule' is 1 unit tall.\n" +
                               "4. Attach limb segments using 'ParentId'. Keep transformations logical.\n\n" +
                               "Construct a high-fidelity, correctly oriented anatomical assembly. USE MATERIALS (e.g., Glass for eyes/cockpits, Metal for weapons).\n\n";
                _enginePane.SendPrompt(primer + "USER REQUEST: " + prompt);
                _discoPane.AppendLog("System", "Blueprint Protocol Dispatched...");
            };

            _enginePane.JsonResponseReceived += json => {
                _discoPane.AppendLog("AI Engine", "3D Blueprint Received. Parsing...");
                _nexusService.ProcessJson(json);
            };

            _enginePane.LogMessage += (sender, msg) => {
                _discoPane.AppendLog(sender.ToString(), msg);
            };

            _scenePane.LogMessage += (sender, msg) => {
                _discoPane.AppendLog("Scene Bridge", msg);
            };

            _visionPane.VisionScanRequested += (img, category) => {
                Clipboard.SetImage(img);
                _discoPane.AppendLog("Vision Lab", $"Image copied to Clipboard.");
                _discoPane.AppendLog("Vision Lab", $"Initiating '{category}' scan...");
                _visionPane.SetStatus("IMAGE COPIED // PASTE INTO AI WINDOW IF NEEDED", NexusStyles.AccentIndigo);

                string primer = "## 3D VISUAL DECOMPOSITION PROTOCOL\n" +
                               "You are the LEAD ARCHITECT. You have been provided an image of a " + category + " (It is in your clipboard, or attached).\n" +
                               "1. Analyze the proportions: Chassis, Wheels, Wings, Fenders, etc.\n" +
                               "2. Extract exactly how many 'Parts' are needed to represent this in 3D.\n" +
                               "3. Return ONLY a 'Model Recipe' JSON.\n" +
                               "### SCHEMA: Model Recipe\n" +
                               "{ \"Name\": \"" + category + "_Scanned\", \"Parts\": [ { \"Id\": \"uid\", \"ParentId\": \"optional\", \"Shape\": \"Box|Sphere|Cylinder|Cone|Capsule|Torus\", \"Position\": [x,y,z], \"Rotation\": [p,y,r], \"Scale\": [x,y,z], \"ColorHex\": \"#hex\", \"Material\": \"Plastic|Metal|Glass|Leather|Rubber|Glow\", \"Operation\": \"Union|Subtract\" } ] }\n\n" +
                               "COORDINATES: Y is UP. Primitives are 1-unit normalized.\n" +
                               "AESTHETICS: Use 'Material' to match photo texture (e.g. Glass windows, Rubber tires, Metal rims, Glow lights).\n" +
                               "[SYSTEM: I have pasted the image for you. If not, please look at the attached media.]";

                _enginePane.SendPrompt(primer);
            };
        }

        private Panel CreatePaneWrapper(string title, Color accent)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = NexusStyles.BackColor };
            
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = NexusStyles.HeaderHeight,
                BackColor = NexusStyles.CardColor
            };

            var lblTitle = new Label
            {
                Text = title,
                ForeColor = accent,
                Font = NexusStyles.HeaderFont,
                AutoSize = false,
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Width = 250
            };

            var accentBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 2,
                BackColor = accent
            };

            header.Controls.Add(lblTitle);
            header.Controls.Add(accentBar);

            var content = new Panel
            {
                Name = "ContentPanel",
                Dock = DockStyle.Fill,
                Padding = new Padding(NexusStyles.PanePadding)
            };

            p.Controls.Add(content);
            p.Controls.Add(header);
            return p;
        }
    }
}
