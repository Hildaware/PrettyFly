using System.IO;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin;

namespace PrettyFly;

public class FontManager : IDisposable
{
    private const float BakedSize = 48f;
    public static float AtlasBakedSize => BakedSize;

    private readonly IFontAtlas _atlas;
    private readonly IFontHandle _defaultHandle;
    private readonly Dictionary<SingleFontSpec, IFontHandle> _customHandles = new();

    public FontManager(IDalamudPluginInterface pluginInterface)
    {
        _atlas = pluginInterface.UiBuilder.FontAtlas;
        var fontPath = Path.Combine(pluginInterface.AssemblyLocation.DirectoryName!, "Media", "Fonts", "Miedinger.ttf");

        _defaultHandle = _atlas.NewDelegateFontHandle(
            e => e.OnPreBuild(toolkit =>
            {
                e.Font = toolkit.AddFontFromFile(fontPath, new SafeFontConfig { SizePx = BakedSize });
            }));
    }

    public IFontHandle GetHandle(SingleFontSpec? spec)
    {
        if (spec == null) return _defaultHandle;
        if (!_customHandles.TryGetValue(spec, out var h))
        {
            h = (spec with { SizePx = BakedSize }).CreateFontHandle(_atlas);
            _customHandles[spec] = h;
        }
        return h;
    }

    public void ReleaseHandle(SingleFontSpec? spec)
    {
        if (spec != null && _customHandles.Remove(spec, out var h))
            h.Dispose();
    }

    public bool Ready => _defaultHandle.Available;

    public void Dispose()
    {
        _defaultHandle.Dispose();
        foreach (var h in _customHandles.Values) h.Dispose();
        GC.SuppressFinalize(this);
    }
}
