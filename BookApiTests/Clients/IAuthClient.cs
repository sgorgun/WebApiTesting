namespace BookApiTests.Clients;

public interface IAuthClient
{
    Task<string?> GetAccessTokenAsync();
    Task AttachBearerAsync(HttpRequestMessage request);
}

