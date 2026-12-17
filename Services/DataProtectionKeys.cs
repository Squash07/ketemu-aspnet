using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Ketemu.Services;

/// <summary>
/// Keeps the Data Protection key (used for the login cookie, antiforgery tokens and TempData)
/// in the DATAPROTECTION_KEY environment variable instead of the container's disk.
/// The free hosting restarts the container when it wakes up from sleep, and without a fixed
/// key every restart would log users out and break forms that were already open.
/// </summary>
public static class DataProtectionKeys
{
    public const string EnvName = "DATAPROTECTION_KEY";
    public const string AppName = "Ketemu";

    public static void Configure(IServiceCollection services, string? base64Key)
    {
        var dp = services.AddDataProtection().SetApplicationName(AppName);
        if (string.IsNullOrWhiteSpace(base64Key))
        {
            // Local development: keys live in memory/on disk as usual.
            return;
        }
        var text = Encoding.UTF8.GetString(Convert.FromBase64String(base64Key.Trim())).TrimStart('\uFEFF');
        var xml = XDocument.Parse(text).Root!;
        services.Configure<KeyManagementOptions>(o => o.XmlRepository = new FixedXmlRepository(xml));
        dp.DisableAutomaticKeyGeneration();
    }

    /// <summary>Creates a new key valid for 10 years and returns it as one Base64 line for the environment variable.</summary>
    public static string Generate()
    {
        var dir = Directory.CreateTempSubdirectory("ketemu-dp");
        try
        {
            var services = new ServiceCollection();
            services.AddDataProtection().SetApplicationName(AppName).PersistKeysToFileSystem(dir);
            using var sp = services.BuildServiceProvider();
            var now = DateTimeOffset.UtcNow;
            sp.GetRequiredService<IKeyManager>().CreateNewKey(now, now.AddYears(10));
            var file = dir.GetFiles("key-*.xml").Single();
            return Convert.ToBase64String(File.ReadAllBytes(file.FullName));
        }
        finally
        {
            dir.Delete(true);
        }
    }

    private sealed class FixedXmlRepository : IXmlRepository
    {
        private readonly XElement _key;

        public FixedXmlRepository(XElement key)
        {
            _key = key;
        }

        public IReadOnlyCollection<XElement> GetAllElements() => new[] { new XElement(_key) };

        public void StoreElement(XElement element, string friendlyName)
        {
            // The key comes from the environment and is never changed by the app.
        }
    }
}
