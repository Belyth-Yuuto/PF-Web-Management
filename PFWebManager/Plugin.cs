using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using System.IO;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using PFWebManager.Windows;
// Stuff i added 
using Dalamud.Game.ClientState.Party; // It has all the information about the party you are in
using Dalamud.Game.Gui.PartyFinder.Types; // It has all the info from party finder.
//Stuff needed for Duty and Row Sheets reading
using Lumina.Excel;
using Lumina.Excel.Sheets;
//Dictionary!
using System.Collections.Generic;


namespace PFWebManager;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    //Declarations of the services being used, and everyone can get interact with it inside the plugin and starting the value empty.
    [PluginService] internal static IPartyFinderGui PartyFinderGUI {get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;

    private const string CommandName = "/pfwmanager";

    public Configuration Configuration { get; init; }

    public readonly WindowSystem WindowSystem = new("PFWebManager");
    private ConfigWindow ConfigWindow { get; init; }
    private MainWindow MainWindow { get; init; }

    public PFInfo CurrentPF { get; private set; } = new();

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        // You might normally want to embed resources and load them from the manifest stream
        var goatImagePath = Path.Combine(PluginInterface.AssemblyLocation.Directory?.FullName!, "goat.png");

        PartyFinderGUI.ReceiveListing += OnReceiveListing; 

        ConfigWindow = new ConfigWindow(this);
        MainWindow = new MainWindow(this, goatImagePath);

        WindowSystem.AddWindow(ConfigWindow);
        WindowSystem.AddWindow(MainWindow);


        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "A useful message to display in /xlhelp"
        });

        // Tell the UI system that we want our windows to be drawn through the window system
        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;

        // This adds a button to the plugin installer entry of this plugin which allows
        // toggling the display status of the configuration ui
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;

        // Adds another button doing the same but for the main ui of the plugin
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;

        // Add a simple message to the log with level set to information
        // Use /xllog to open the log window in-game
        // Example Output: 00:57:54.959 | INF | [PFWebManager] ===A cool log message from Sample Plugin===
        Log.Information($"===A cool log message from {PluginInterface.Manifest.Name}===");

    }

    public Dictionary<ulong, PFInfo> Listings { get; } = new();

    public class PFInfo
    {
        public string Name {get; set;} = string.Empty;
        public string Description {get; set;} = string.Empty;
        public ushort SlotsFill {get; set;}
//        public RowRef<ContentFinderCondition> Duty {get; set;}
        public string DutyN {get; set;} = string.Empty;
        public byte Slots {get; set;}
        public string DutyType {get; set;} = string.Empty;
        public List<uint> SlotJobs {get; set;} = new();

    }


    //Creating another variable to write.
    public PFInfo? MyPf {get; private set;}

    //This is called each time it reads a new PF. So it checks multiple time.
    private void OnReceiveListing(IPartyFinderListing listing, IPartyFinderListingEventArgs args)
    {
        var jobIds = new List<uint>();

        foreach (byte slot in listing.RawJobsPresent)
        {
            if (slot != 0)
            {
                jobIds.Add(slot);
            }
            else
            {
                jobIds.Add(0);
            }
        }

        var info = new PFInfo
        {
            Name = listing.Name.TextValue,
            Description = listing.Description.TextValue,
            Slots = listing.SlotsAvailable,
            SlotsFill = listing.SlotsFilled,
            DutyN = listing.Duty.ValueNullable?.Name.ToString() ?? "Unknown",
            DutyType = listing.Duty.ValueNullable?.ContentType.ValueNullable?.Name.ToString() ?? "Unknown",
            SlotJobs = jobIds

        };

        this.Listings[listing.Id] = info;

        if (listing.ContentId == Plugin.PlayerState.ContentId)
        {
            this.MyPf = info;
            return;
        }
        else
        {
            this.MyPf = null;
        }
    }

    public void Dispose()
    {
        // Unregister all actions to not leak anything during disposal of plugin
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        
        WindowSystem.RemoveAllWindows();

        ConfigWindow.Dispose();
        MainWindow.Dispose();

        CommandManager.RemoveHandler(CommandName);
        //Each time i disable the plugin removes it from memory.
        PartyFinderGUI.ReceiveListing -= OnReceiveListing;
    }

    private void OnCommand(string command, string args)
    {
        // In response to the slash command, toggle the display status of our main ui
        MainWindow.Toggle();
    }
    
    public void ToggleConfigUi() => ConfigWindow.Toggle();
    public void ToggleMainUi() => MainWindow.Toggle();
}
