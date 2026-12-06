using Barotrauma.Plugins;
using Microsoft.Xna.Framework;

using System.Runtime.CompilerServices;
[assembly: IgnoresAccessChecksTo("BarotraumaCore")]
[assembly: IgnoresAccessChecksTo("Barotrauma")]
[assembly: IgnoresAccessChecksTo("DedicatedServer")]

namespace ColorfulHealthScanner;
public partial class Plugin : IBarotraumaPlugin
{
    public static readonly IDebugConsole DebugConsole = PluginServiceProvider.GetService<IDebugConsole>();
    public static readonly IHarmonyProvider HarmonyProvider = PluginServiceProvider.GetService<IHarmonyProvider>();
    public static readonly ISettingsService Settings = PluginServiceProvider.GetService<ISettingsService>();

    public void Init()
    {
        HarmonyProvider.PatchAll();

        InitProjectSpecific();

#if SERVER
        DebugConsole.NewMessage("Server plugin loaded", Color.Lime);
#elif CLIENT
        DebugConsole.NewMessage("Client plugin loaded", Color.Lime);
#endif
    }

    public void Dispose()
    {
#if SERVER
        DebugConsole.NewMessage("Server plugin unloaded", Color.Lime);
#elif CLIENT
        DebugConsole.NewMessage("Client plugin unloaded", Color.Lime);
#endif
    }

    public partial void InitProjectSpecific();


    public void OnContentLoaded()
    {

    }
}
