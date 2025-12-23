using BookApiTests.Clients;
using BookApiTests.Configuration;
using BookApiTests.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;
using AventStack.ExtentReports;
using AventStack.ExtentReports.Reporter;
using NUnit.Framework.Interfaces;

namespace BookApiTests.TestHooks;

public abstract class TestBase
{
    private const string HttpClientName = "BooksApiClient";

    protected TestSettings Settings = null!;
    protected HttpClient HttpClient = null!;
    protected IBookApiClient BookClient = null!;
    protected IAuthClient AuthClient = null!;
    protected ILogger Logger = null!;
    protected ExtentReports Extent = null!;
    protected ExtentTest? CurrentTest;

    private readonly List<Guid> _booksToCleanup = new();

    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        Settings = ConfigurationFactory.Build();

        var services = new ServiceCollection();
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            if (Enum.TryParse<LogLevel>(Settings.Execution.LogLevel, true, out var level))
            {
                builder.SetMinimumLevel(level);
            }
        });

        services.AddSingleton(Settings.Api);
        services.AddSingleton(Settings.Execution);
        services.AddSingleton<IAuthClient, AuthClient>();
        services.AddTransient<AuthDelegatingHandler>();
        services.AddTransient<RetryDelegatingHandler>();

        services.AddHttpClient(HttpClientName, client =>
        {
            client.BaseAddress = new Uri(Settings.Api.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(Settings.Execution.DefaultTimeoutSeconds);
        })
        .AddHttpMessageHandler<AuthDelegatingHandler>()
        .AddHttpMessageHandler<RetryDelegatingHandler>()
        .AddTypedClient<IBookApiClient, BookApiClient>();

        var provider = services.BuildServiceProvider();

        Logger = provider.GetRequiredService<ILogger<TestBase>>();
        BookClient = provider.GetRequiredService<IBookApiClient>();
        AuthClient = provider.GetRequiredService<IAuthClient>();
        HttpClient = provider.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);

        var reportsDir = Path.Combine(TestContext.CurrentContext.WorkDirectory, "TestResults");
        Directory.CreateDirectory(reportsDir);
        var spark = new ExtentSparkReporter(Path.Combine(reportsDir, "ExtentReport.html"));
        Extent = new ExtentReports();
        Extent.AttachReporter(spark);
    }

    [SetUp]
    public void SetUpTest()
    {
        CurrentTest = Extent.CreateTest(TestContext.CurrentContext.Test.Name);
    }

    [TearDown]
    public async Task CleanupCreatedBooksAsync()
    {
        foreach (var bookId in _booksToCleanup.ToArray())
        {
            var status = await BookClient.DeleteBookAsync(bookId);
            Logger.LogInformation("Cleanup delete for {BookId} responded with {Status}", bookId, status);
            _booksToCleanup.Remove(bookId);
        }

        // Log result to report
        if (CurrentTest != null)
        {
            var outcome = TestContext.CurrentContext.Result.Outcome.Status;
            var message = TestContext.CurrentContext.Result.Message;
            var stack = TestContext.CurrentContext.Result.StackTrace;
            switch (outcome)
            {
                case TestStatus.Passed:
                    CurrentTest.Pass("Passed");
                    break;
                case TestStatus.Failed:
                    CurrentTest.Fail(message ?? "Failed").Fail(stack);
                    break;
                case TestStatus.Skipped:
                    CurrentTest.Skip(message ?? "Skipped");
                    break;
                default:
                    CurrentTest.Info($"Status: {outcome}");
                    break;
            }
        }
    }

    [OneTimeTearDown]
    public void GlobalTeardown()
    {
        HttpClient.Dispose();
        Extent.Flush();
    }

    protected void TrackForCleanup(Guid id)
    {
        if (!_booksToCleanup.Contains(id))
        {
            _booksToCleanup.Add(id);
        }
    }

    protected static CreateBookModel BuildBook(string? titleSuffix = null)
    {
        var suffix = titleSuffix ?? Guid.NewGuid().ToString("N")[..8];
        return new CreateBookModel
        {
            Title = $"Test Book {suffix}",
            Author = $"Author {suffix}",
            Isbn = $"978-1-{Random.Shared.Next(100000000, 999999999)}",
            PublishedDate = DateTime.UtcNow.Date
        };
    }

    protected static async Task AssertProblemDetailsAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.That(problem, Is.Not.Null, "ProblemDetails should be present");
        if (problem?.Status is not null)
        {
            Assert.That(problem.Status, Is.EqualTo((int)expectedStatus));
        }
        Assert.That(problem?.Title, Is.Not.Null.And.Not.Empty);
    }

    protected async Task<HttpResponseMessage> SendRawAsync(HttpRequestMessage request)
    {
        await AuthClient.AttachBearerAsync(request);
        return await HttpClient.SendAsync(request);
    }
}

