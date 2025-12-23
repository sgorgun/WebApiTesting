using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Binder;

namespace BookApiTests.Configuration;

public class ApiSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string BooksEndpoint { get; set; } = "/Books";
    public string TokenUrl { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string GrantType { get; set; } = "client_credentials";
    public int DefaultPageSize { get; set; } = 25;
}

public class ExecutionSettings
{
    public int DefaultTimeoutSeconds { get; set; } = 30;
    public int RetryCount { get; set; } = 3;
    public string LogLevel { get; set; } = "Information";
}

public class TestSettings
{
    [ConfigurationKeyName("ApiSettings")]
    public ApiSettings Api { get; set; } = new();

    [ConfigurationKeyName("TestSettings")]
    public ExecutionSettings Execution { get; set; } = new();
}

public static class ConfigurationFactory
{
    public static TestSettings Build()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();

        var settings = configuration.Get<TestSettings>() ?? new TestSettings();

        return settings;
    }
}

