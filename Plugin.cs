using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using PrettyFly.GameInterop;

namespace PrettyFly;

// ReSharper disable once UnusedType.Global
public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/prettyfly";

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly ICommandManager _commandManager;
    private readonly CombatEventListener _combatListener;
    private readonly FlyTextManager _flyTextManager;
    private readonly FlyTextRenderer _flyTextRenderer;
    private readonly FontManager _fontManager;
    private readonly WindowSystem _windowSystem;
    private readonly ConfigWindow _configWindow;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        IFlyTextGui flyTextGui,
        IGameGui gameGui,
        IObjectTable objectTable,
        IFramework framework,
        ICommandManager commandManager,
        IGameInteropProvider gameInterop,
        IDataManager dataManager,
        ITextureProvider textureProvider)
    {
        _pluginInterface = pluginInterface;
        _commandManager = commandManager;

        var config = pluginInterface.GetPluginConfig() as Configuration.Configuration ?? new Configuration.Configuration();

        _combatListener = new CombatEventListener(gameInterop, objectTable, config);
        _flyTextManager = new FlyTextManager(config, flyTextGui, objectTable, framework, _combatListener, dataManager);
        _fontManager = new FontManager(pluginInterface);
        _flyTextRenderer = new FlyTextRenderer(_flyTextManager, config, gameGui, _fontManager, textureProvider);

        var zoneOverlay = new ZoneOverlay(config, pluginInterface);
        _configWindow = new ConfigWindow(config, pluginInterface, zoneOverlay, _fontManager, _flyTextManager);

        _windowSystem = new WindowSystem("PrettyFly");
        _windowSystem.AddWindow(_configWindow);
        _windowSystem.AddWindow(zoneOverlay);

        pluginInterface.UiBuilder.Draw += _windowSystem.Draw;
        pluginInterface.UiBuilder.Draw += _flyTextRenderer.Draw;
        pluginInterface.UiBuilder.OpenConfigUi += OpenConfigUi;

        _commandManager.AddHandler(CommandName, new Dalamud.Game.Command.CommandInfo(OnCommand)
        {
            HelpMessage = "Open the PrettyFly config window."
        });
    }

    private void OnCommand(string command, string args) => _configWindow.Toggle();

    private void OpenConfigUi() => _configWindow.Toggle();

    public void Dispose()
    {
        _commandManager.RemoveHandler(CommandName);
        _pluginInterface.UiBuilder.OpenConfigUi -= OpenConfigUi;
        _pluginInterface.UiBuilder.Draw -= _flyTextRenderer.Draw;
        _pluginInterface.UiBuilder.Draw -= _windowSystem.Draw;
        _flyTextManager.Dispose();
        _combatListener.Dispose();
        _fontManager.Dispose();
    }
}
