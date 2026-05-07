using System.IO;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin;

namespace PrettyFly;

public class FontManager : IDisposable
{
    private const float BakedSize = 48f;
    public static float AtlasBakedSize => BakedSize;

    private readonly IFontHandle _fontHandle;

    public FontManager(IDalamudPluginInterface pluginInterface)
    {
        var fontPath = Path.Combine(pluginInterface.AssemblyLocation.DirectoryName!, "Media", "Fonts", "Miedinger.ttf");

        _fontHandle = pluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
            e => e.OnPreBuild(toolkit =>
            {
                e.Font = toolkit.AddFontFromFile(fontPath, new SafeFontConfig { SizePx = BakedSize });
            }));
    }

    public bool Ready => _fontHandle.Available;

    // Push the font as the current ImGui font. Dispose the returned handle to pop.
    public IDisposable Push() => _fontHandle.Push();

    public void Dispose() => _fontHandle.Dispose();
}
