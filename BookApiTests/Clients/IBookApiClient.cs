using System.Net;
using BookApiTests.Models;

namespace BookApiTests.Clients;

public interface IBookApiClient
{
    Task<(HttpStatusCode Status, Book? Book)> CreateBookAsync(CreateBookModel request);
    Task<(HttpStatusCode Status, List<Book>? Books)> GetBooksAsync(int? skip = null, int? take = null);
    Task<(HttpStatusCode Status, Book? Book)> GetBookAsync(Guid id);
    Task<HttpStatusCode> UpdateBookAsync(Guid id, CreateBookModel request);
    Task<HttpStatusCode> DeleteBookAsync(Guid id);
}

