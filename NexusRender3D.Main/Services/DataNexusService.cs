using System;
using System.Text.Json;

namespace NexusRender3D.Main.Services
{
    public class DataNexusService
    {
        public event Action<string> RenderRequested;

        public void ProcessJson(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                // Detect 3D Sculpting Actions (Object or Array)
                if (root.ValueKind == JsonValueKind.Object || root.ValueKind == JsonValueKind.Array)
                {
                    // Check for valid actions if it's an object
                    bool isValid = true;
                    if (root.ValueKind == JsonValueKind.Object)
                    {
                        if (root.TryGetProperty("action", out var action))
                        {
                            string val = action.GetString();
                            isValid = (val == "spawn" || val == "clear" || val == "world");
                        }
                        else if (root.TryGetProperty("Parts", out _) || root.TryGetProperty("parts", out _))
                        {
                            isValid = true; // Structured assembly
                        }
                        else
                        {
                            isValid = false;
                        }
                    }
                    
                    if (isValid) RenderRequested?.Invoke(json);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing AI JSON for 3D: {ex.Message}");
            }
        }
    }
}
