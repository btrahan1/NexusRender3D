using System;
using System.Drawing;
using System.Windows.Forms;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using NexusRender3D.Main.Core;

namespace NexusRender3D.Main.Panes
{
    public class EnginePane : UserControl
    {
        private WebView2 _webView;
        private bool _isInitialized = false;
        public event Action<string> JsonResponseReceived;
        public event Action<string, string> LogMessage;

        public EnginePane()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = NexusStyles.BackColor;
            InitializeWebView();
        }

        private async void InitializeWebView()
        {
            _webView = new WebView2 { Dock = DockStyle.Fill };
            this.Controls.Add(_webView);

            try
            {
                await _webView.EnsureCoreWebView2Async();
                _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
                _webView.CoreWebView2.Navigate("https://aistudio.google.com/app/");
                
                LogMessage?.Invoke("System", "AI Engine: Initializing Scraper...");
                InjectScraperWatcher();
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke("Error", $"WebView2 Init Failed: {ex.Message}");
            }
        }

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            var message = e.TryGetWebMessageAsString();
            if (message.StartsWith("SCRAPE:"))
            {
                string rawContent = message.Replace("SCRAPE:", "");
                ExtractJson(rawContent);
            }
            else if (message.StartsWith("LOG:"))
            {
                LogMessage?.Invoke("JS", message.Substring(4));
            }
        }

        private void ExtractJson(string content)
        {
            // Simple robust regex for objects and arrays
            var match = Regex.Match(content, @"\{[\s\S]*\}|\[[\s\S]*\]");
            if (match.Success)
            {
                LogMessage?.Invoke("Scraper", "JSON Found! Dispatching...");
                JsonResponseReceived?.Invoke(match.Value);
            }
            else
            {
                LogMessage?.Invoke("Scraper", "No JSON found in turn.");
            }
        }

        public async void SendPrompt(string prompt)
        {
            if (!_isInitialized) return;

            var escapedText = JsonSerializer.Serialize(prompt);
            string script = $@"
                (async function(text) {{
                    const log = (msg) => window.chrome.webview.postMessage('LOG: [Injection] ' + msg);
                    
                    const promptSelectors = [
                        'textarea[placeholder*=""typing a prompt""]',
                        'textarea.ms-autosize-textarea',
                        'div[contenteditable=""true""]',
                        '.prompt-textarea',
                        '.ql-editor'
                    ];

                    let targetEl = null;
                    for (const selector of promptSelectors) {{
                        targetEl = document.querySelector(selector);
                        if (targetEl) {{
                            log('Found prompt box via: ' + selector);
                            break;
                        }}
                    }}

                    if (!targetEl) {{
                        log('CRITICAL: Prompt box not found!');
                        return;
                    }}

                    // Inject Text
                    if (targetEl.tagName === ""TEXTAREA"" || targetEl.tagName === ""INPUT"") {{
                        targetEl.value = text;
                    }} else {{
                        targetEl.innerText = text;
                        if (targetEl.classList.contains('ql-editor')) {{
                            targetEl.innerHTML = '<p>' + text + '</p>';
                        }}
                    }}
                    targetEl.dispatchEvent(new Event('input', {{ bubbles: true }}));
                    targetEl.dispatchEvent(new Event('change', {{ bubbles: true }}));

                    await new Promise(r => setTimeout(r, 600));

                    // Click Run
                    const buttons = Array.from(document.querySelectorAll('button'));
                    const runButton = buttons.find(b => 
                        (b.innerText.includes('Run') || b.getAttribute('aria-label')?.includes('Run') || b.querySelector('mat-icon')?.innerText === 'play_arrow') && 
                        !b.disabled
                    );

                    if (runButton) {{
                        log('Found Run button. Clicking...');
                        runButton.click();
                    }} else {{
                        log('Run button not found. Falling back to Ctrl+Enter.');
                        targetEl.focus();
                        targetEl.dispatchEvent(new KeyboardEvent('keydown', {{ 
                            key: 'Enter', code: 'Enter', ctrlKey: true, bubbles: true 
                        }}));
                    }}
                }})({escapedText});";

            await _webView.CoreWebView2.ExecuteScriptAsync(script);
        }

        private async void InjectScraperWatcher()
        {
            string watcherScript = @"
                let stableCycles = 0;
                let lastScrapedContent = '';

                setInterval(() => {
                    const buttons = Array.from(document.querySelectorAll('button'));
                    const isStopPresent = buttons.some(b => b.innerText.includes('Stop') || b.querySelector('mat-icon')?.innerText === 'stop' || b.getAttribute('aria-label')?.includes('Stop'));
                    const runBtn = buttons.find(b => b.innerText.includes('Run') || b.getAttribute('aria-label')?.includes('Run'));
                    const isGenerating = isStopPresent || (runBtn && runBtn.disabled);

                    if (!isGenerating && stableCycles < 3) {
                        stableCycles++;
                        if (stableCycles === 3) {
                            const chatTurns = document.querySelectorAll('ms-chat-turn');
                            if (chatTurns.length > 0) {
                                const content = chatTurns[chatTurns.length - 1].innerText;
                                if (content !== lastScrapedContent) {
                                    window.chrome.webview.postMessage('SCRAPE:' + content);
                                    lastScrapedContent = content;
                                }
                            } else {
                                // Fallback
                                const responses = document.querySelectorAll('.model-response-text, .response-content');
                                if (responses.length > 0) {
                                    const content = responses[responses.length - 1].innerText;
                                    if (content !== lastScrapedContent) {
                                        window.chrome.webview.postMessage('SCRAPE:' + content);
                                        lastScrapedContent = content;
                                    }
                                }
                            }
                        }
                    } else if (isGenerating) {
                        stableCycles = 0;
                    }
                }, 1000);";

            await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(watcherScript);
            await _webView.CoreWebView2.ExecuteScriptAsync(watcherScript);
        }

        public void Reload() => _webView?.CoreWebView2?.Reload();
    }
}
