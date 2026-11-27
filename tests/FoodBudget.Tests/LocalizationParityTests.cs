using System.Globalization;
using System.Xml.Linq;
using FoodBudget.Web;
using FoodBudget.Web.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FoodBudget.Tests;

public class LocalizationParityTests
{
    private static string FindResourcesDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "FoodBudget.Web", "Resources");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate src/FoodBudget.Web/Resources.");
    }

    private static Dictionary<string, string> LoadResx(string path)
    {
        var doc = XDocument.Load(path);
        return doc.Root!
            .Elements("data")
            .ToDictionary(
                e => e.Attribute("name")!.Value,
                e => e.Element("value")?.Value ?? string.Empty);
    }

    [Fact]
    public void SharedResource_EnAndRuHaveIdenticalNonEmptyKeys()
    {
        var resourcesDir = FindResourcesDir();
        var en = LoadResx(Path.Combine(resourcesDir, "SharedResource.resx"));
        var ru = LoadResx(Path.Combine(resourcesDir, "SharedResource.ru.resx"));

        var missingInRu = en.Keys.Except(ru.Keys).ToList();
        var missingInEn = ru.Keys.Except(en.Keys).ToList();

        Assert.Empty(missingInRu);
        Assert.Empty(missingInEn);
        Assert.All(en, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"Empty EN value for key {kv.Key}"));
        Assert.All(ru, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"Empty RU value for key {kv.Key}"));
    }

    [Fact]
    public void LocalizedIdentityErrorDescriber_TranslatesInRuAndEn()
    {
        var factory = new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }),
            NullLoggerFactory.Instance);

        var localizer = new StringLocalizer<SharedResource>(factory);
        var describer = new LocalizedIdentityErrorDescriber(localizer);

        var prev = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            var enErr = describer.PasswordTooShort(8);
            Assert.Contains("8", enErr.Description);
            Assert.Contains("characters", enErr.Description);

            CultureInfo.CurrentUICulture = new CultureInfo("ru");
            var ruErr = describer.PasswordTooShort(8);
            Assert.Contains("8", ruErr.Description);
            Assert.Contains("символов", ruErr.Description);
        }
        finally
        {
            CultureInfo.CurrentUICulture = prev;
        }
    }
}
