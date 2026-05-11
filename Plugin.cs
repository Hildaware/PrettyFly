using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using PrettyFly.GameInterop;

namespace PrettyFly;

// ReSharper disable once UnusedType.Global
public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/prettyfly";
    private readonly CombatEventListener _combatListener;
    private readonly ICommandManager _commandManager;
    private readonly ConfigWindow _configWindow;
    private readonly FlyTextManager _flyTextManager;
    private readonly FlyTextRenderer _flyTextRenderer;
    private readonly FontManager _fontManager;

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly WindowSystem _windowSystem;

    public Plugin(IDalamudPluginInterface pluginInterface, IFlyTextGui flyTextGui, IGameGui gameGui,
        IObjectTable objectTable, IFramework framework, ICommandManager commandManager,
        IGameInteropProvider gameInterop,
        IDataManager dataManager, ITextureProvider textureProvider, IPluginLog log)
    {
        _pluginInterface = pluginInterface;
        _commandManager = commandManager;

        var config = pluginInterface.GetPluginConfig() as Configuration.Configuration ??
                     new Configuration.Configuration();

        var bystanderFilter = new BystanderFilter(config);
        _combatListener = new CombatEventListener(gameInterop, objectTable, bystanderFilter, config);
        _flyTextManager = new FlyTextManager(config, flyTextGui, framework, _combatListener, dataManager, log);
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
        pluginInterface.UiBuilder.OpenMainUi += OpenConfigUi;

        _commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the PrettyFly config window."
        });
    }

    public void Dispose()
    {
        _commandManager.RemoveHandler(CommandName);
        _pluginInterface.UiBuilder.OpenConfigUi -= OpenConfigUi;
        _pluginInterface.UiBuilder.OpenMainUi -= OpenConfigUi;
        _pluginInterface.UiBuilder.Draw -= _flyTextRenderer.Draw;
        _pluginInterface.UiBuilder.Draw -= _windowSystem.Draw;
        _flyTextManager.Dispose();
        _combatListener.Dispose();
        _fontManager.Dispose();
    }

    private void OnCommand(string command, string args)
    {
        _configWindow.Toggle();
    }

    private void OpenConfigUi()
    {
        _configWindow.Toggle();
    }
}