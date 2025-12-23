using System.Net;
using System.Net.Http.Json;
using BookApiTests.Models;
using BookApiTests.TestHooks;
using NUnit.Framework;

namespace BookApiTests.Tests;

public class BooksApiTests : TestBase
{
    [Test]
    public async Task CreateBook_ShouldReturn201AndPersistedBook()
    {
        var request = BuildBook();

        var (status, created) = await BookClient.CreateBookAsync(request);

        Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created!.Title, Is.EqualTo(request.Title));
            Assert.That(created.Author, Is.EqualTo(request.Author));
            Assert.That(created.Isbn, Is.EqualTo(request.Isbn));
            Assert.That(created.PublishedDate.Date, Is.EqualTo(request.PublishedDate.Date));
        });
        TrackForCleanup(created!.Id);
    }

    [Test]
    public async Task CreateBook_DuplicateIsRejected()
    {
        var request = BuildBook("dup");
        var (firstStatus, firstBook) = await BookClient.CreateBookAsync(request);
        Assert.That(firstStatus, Is.EqualTo(HttpStatusCode.Created));
        TrackForCleanup(firstBook!.Id);

        var (secondStatus, _) = await BookClient.CreateBookAsync(request);

        Assert.That(secondStatus == HttpStatusCode.Conflict || secondStatus == HttpStatusCode.BadRequest,
            Is.True, "Expected conflict or bad request when creating duplicate book");
    }

    [Test]
    public async Task GetAllBooks_ReturnsListWithExpectedFields()
    {
        var (status, books) = await BookClient.GetBooksAsync(take: Settings.Api.DefaultPageSize);

        Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(books, Is.Not.Null);
        Assert.That(books, Is.Not.Empty);

        var first = books!.First();
        Assert.Multiple(() =>
        {
            Assert.That(first.Title, Is.Not.Null.And.Not.Empty);
            Assert.That(first.Author, Is.Not.Null.And.Not.Empty);
            Assert.That(first.PublishedDate, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task GetBookById_ReturnsCreatedBook()
    {
        var request = BuildBook("get");
        var (createStatus, created) = await BookClient.CreateBookAsync(request);
        Assert.That(createStatus, Is.EqualTo(HttpStatusCode.Created));
        TrackForCleanup(created!.Id);

        var (status, book) = await BookClient.GetBookAsync(created!.Id);

        Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(book, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(book!.Id, Is.EqualTo(created.Id));
            Assert.That(book.Title, Is.EqualTo(request.Title));
            Assert.That(book.Author, Is.EqualTo(request.Author));
            Assert.That(book.Isbn, Is.EqualTo(request.Isbn));
        });
    }

    [Test]
    public async Task GetBookById_NonExistent_Returns404()
    {
        var (status, _) = await BookClient.GetBookAsync(Guid.NewGuid());
        Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task GetBookById_Invalid_Returns400()
    {
        var response = await SendRawAsync(new HttpRequestMessage(HttpMethod.Get, $"{Settings.Api.BooksEndpoint}/not-a-guid"));
        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task UpdateBook_ValidRequest_Succeeds()
    {
        var initial = BuildBook("update");
        var (createStatus, created) = await BookClient.CreateBookAsync(initial);
        Assert.That(createStatus, Is.EqualTo(HttpStatusCode.Created));
        TrackForCleanup(created!.Id);

        var updated = BuildBook("updated");
        updated.Isbn = created!.Isbn; // keep same isbn to avoid conflicts

        var updateStatus = await BookClient.UpdateBookAsync(created.Id, updated);
        Assert.That(updateStatus, Is.EqualTo(HttpStatusCode.NoContent));

        var (getStatus, book) = await BookClient.GetBookAsync(created.Id);
        Assert.That(getStatus, Is.EqualTo(HttpStatusCode.OK));
        Assert.Multiple(() =>
        {
            Assert.That(book!.Title, Is.EqualTo(updated.Title));
            Assert.That(book.Author, Is.EqualTo(updated.Author));
        });
    }

    [Test]
    public async Task UpdateBook_NonExistent_Returns404()
    {
        var update = BuildBook("missing");
        var status = await BookClient.UpdateBookAsync(Guid.NewGuid(), update);
        Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task UpdateBook_InvalidId_Returns400()
    {
        var update = BuildBook("bad");
        var req = new HttpRequestMessage(HttpMethod.Put, $"{Settings.Api.BooksEndpoint}/invalid-id")
        {
            Content = JsonContent.Create(update)
        };
        var response = await SendRawAsync(req);
        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task DeleteBook_ValidId_SucceedsAndRemoves()
    {
        var request = BuildBook("delete");
        var (createStatus, created) = await BookClient.CreateBookAsync(request);
        Assert.That(createStatus, Is.EqualTo(HttpStatusCode.Created));

        var deleteStatus = await BookClient.DeleteBookAsync(created!.Id);
        Assert.That(deleteStatus, Is.EqualTo(HttpStatusCode.NoContent));

        var (getStatus, _) = await BookClient.GetBookAsync(created.Id);
        Assert.That(getStatus, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task DeleteBook_NonExistent_Returns404()
    {
        var status = await BookClient.DeleteBookAsync(Guid.NewGuid());
        Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task DeleteBook_InvalidId_Returns400()
    {
        var response = await SendRawAsync(new HttpRequestMessage(HttpMethod.Delete, $"{Settings.Api.BooksEndpoint}/bad-id"));
        await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest);
    }
}

