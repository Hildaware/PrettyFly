using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using Dalamud.Interface.FontIdentifier;
using Newtonsoft.Json;

namespace PrettyFly.Configuration;

public static class ConfigPortability
{
    private const string Prefix = "PFLY1:";

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        TypeNameHandling = TypeNameHandling.Auto,
        Formatting = Formatting.None,
        NullValueHandling = NullValueHandling.Ignore
    };

    public static string Export(Configuration cfg)
    {
        var json = JsonConvert.SerializeObject(cfg, typeof(Configuration), JsonSettings);
        var bytes = Encoding.UTF8.GetBytes(json);

        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, true))
        {
            gzip.Write(bytes, 0, bytes.Length);
        }

        return Prefix + Convert.ToBase64String(output.ToArray());
    }

    public static bool TryImport(string input, out Configuration? imported, out string error)
    {
        imported = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Empty import string.";
            return false;
        }

        var trimmed = input.Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal))
        {
            error = "Not a PrettyFly config string.";
            return false;
        }

        try
        {
            var data = Convert.FromBase64String(trimmed[Prefix.Length..]);
            using var input2 = new MemoryStream(data);
            using var gzip = new GZipStream(input2, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Encoding.UTF8);
            var json = reader.ReadToEnd();

            imported = JsonConvert.DeserializeObject<Configuration>(json, JsonSettings);
            if (imported != null) return true;
            error = "Failed to deserialize configuration.";
            return false;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static int ValidateFonts(Configuration cfg)
    {
        var available = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var family in IFontFamilyId.ListSystemFonts(false))
                if (family is SystemFontFamilyId sys)
                    available.Add(sys.EnglishName);
        }
        catch
        {
            // If enumeration fails, leave fonts as-is — handle creation will fall back.
            return 0;
        }

        var reset = 0;
        foreach (var typeCfg in EnumerateTypeConfigs(cfg))
        {
            var spec = typeCfg.CustomFont;
            if (spec?.FontId.Family is not SystemFontFamilyId sysFamily) continue;
            if (available.Contains(sysFamily.EnglishName)) continue;

            typeCfg.CustomFont = null;
            reset++;
        }

        return reset;
    }

    public static void ApplyTo(Configuration target, Configuration source, FontManager fontManager)
    {
        foreach (var typeCfg in EnumerateTypeConfigs(target))
            fontManager.ReleaseHandle(typeCfg.CustomFont);

        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;

        foreach (var prop in typeof(Configuration).GetProperties(flags))
        {
            if (!prop.CanRead || !prop.CanWrite) continue;
            prop.SetValue(target, prop.GetValue(source));
        }

        foreach (var field in typeof(Configuration).GetFields(flags))
            field.SetValue(target, field.GetValue(source));
    }

    private static IEnumerable<FlyTextTypeConfig> EnumerateTypeConfigs(Configuration cfg)
    {
        return typeof(Configuration)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(FlyTextTypeConfig))
            .Select(p => (FlyTextTypeConfig?) p.GetValue(cfg))
            .Where(c => c != null)!;
    }
}