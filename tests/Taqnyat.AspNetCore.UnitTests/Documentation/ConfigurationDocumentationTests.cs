using System.Collections;
using System.Reflection;
using System.Text.Json;

using Microsoft.Extensions.Configuration;

using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.AspNetCore.UnitTests.Documentation;

/// <summary>
/// Keeps the configuration documentation honest: every setting is in the reference JSON and in configuration.md,
/// and the reference JSON equals the defaults in code ("no static values - only defaults").
/// </summary>
public class ConfigurationDocumentationTests
{
    private static readonly string ReferencePath = RepositoryRoot.File("docs", "appsettings.reference.json");
    private static readonly string DocPath = RepositoryRoot.File("docs", "configuration.md");

    private static IConfigurationRoot Reference() => new ConfigurationBuilder().AddJsonFile(ReferencePath, optional: false).Build();

    [Fact]
    public void The_reference_file_equals_the_defaults_in_code()
    {
        var section = Reference().GetSection("Taqnyat");

        Bound<TaqnyatOptions>(section).ShouldBeEquivalentTo(new TaqnyatOptions());
        Bound<SmsOptions>(section.GetSection("Sms")).ShouldBeEquivalentTo(new SmsOptions());
        Bound<OtpOptions>(section.GetSection("Otp")).ShouldBeEquivalentTo(new OtpOptions());
        Bound<WebhookOptions>(section.GetSection("Webhook")).ShouldBeEquivalentTo(new WebhookOptions());
    }

    [Fact]
    public void Every_setting_appears_in_the_reference_file()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ReferencePath));
        var taqnyat = document.RootElement.GetProperty("Taqnyat");
        var missing = new List<string>();

        CheckPresence(typeof(TaqnyatOptions), taqnyat, "Taqnyat", missing);
        CheckPresence(typeof(SmsOptions), taqnyat.GetProperty("Sms"), "Taqnyat:Sms", missing);
        CheckPresence(typeof(OtpOptions), taqnyat.GetProperty("Otp"), "Taqnyat:Otp", missing);
        CheckPresence(typeof(WebhookOptions), taqnyat.GetProperty("Webhook"), "Taqnyat:Webhook", missing);

        missing.ShouldBeEmpty("settings missing from docs/appsettings.reference.json");
    }

    [Fact]
    public void Every_setting_appears_in_configuration_md()
    {
        var doc = File.ReadAllText(DocPath);
        var keys = new List<string>();
        CollectKeys(typeof(TaqnyatOptions), "Taqnyat", keys);
        CollectKeys(typeof(SmsOptions), "Taqnyat:Sms", keys);
        CollectKeys(typeof(OtpOptions), "Taqnyat:Otp", keys);
        CollectKeys(typeof(WebhookOptions), "Taqnyat:Webhook", keys);

        keys.Where(key => !doc.Contains($"`{key}`", StringComparison.Ordinal) && !doc.Contains($"`{key}:", StringComparison.Ordinal))
            .ShouldBeEmpty("settings missing from docs/configuration.md");
    }

    private static T Bound<T>(IConfiguration section)
        where T : new()
    {
        var value = new T();
        section.Bind(value);
        return value;
    }

    private static IEnumerable<PropertyInfo> Settings(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.CanWrite);

    private static bool IsNested(Type type) => type.IsClass && type.Namespace?.StartsWith("Taqnyat", StringComparison.Ordinal) == true;

    private static void CheckPresence(Type type, JsonElement node, string path, List<string> missing)
    {
        foreach (var property in Settings(type))
        {
            if (!node.TryGetProperty(property.Name, out var child))
            {
                missing.Add($"{path}:{property.Name}");
            }
            else if (IsNested(property.PropertyType))
            {
                CheckPresence(property.PropertyType, child, $"{path}:{property.Name}", missing);
            }
        }
    }

    private static void CollectKeys(Type type, string path, List<string> keys)
    {
        foreach (var property in Settings(type))
        {
            var key = $"{path}:{property.Name}";
            if (IsNested(property.PropertyType))
            {
                CollectKeys(property.PropertyType, key, keys);
            }
            else
            {
                keys.Add(key);
            }
        }
    }
}
