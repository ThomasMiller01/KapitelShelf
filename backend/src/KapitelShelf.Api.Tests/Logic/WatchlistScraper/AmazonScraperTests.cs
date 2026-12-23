// <copyright file="AmazonScraperTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net;
using System.Net.Http.Headers;
using KapitelShelf.Api.DTOs.Watchlist;
using KapitelShelf.Api.Logic.WatchlistScraper;
using NSubstitute;
using RichardSzalay.MockHttp;

namespace KapitelShelf.Api.Tests.Logic.WatchlistScraper;

/// <summary>
/// Tests request selection, partial results and cooldown handling for watchlist searches.
/// </summary>
[TestFixture]
public class AmazonScraperTests
{
    private const string BaseUrl = "https://www.amazon.com/dp/";

    /// <summary>Skip discovery, owned books, fresh results and duplicate links.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Scrape_RequestsOnlyNewDetails()
    {
        using var http = new MockHttpMessageHandler();
        http.Expect(BaseUrl + "SERIES0000").WithExactQueryString("pageSize=50").Respond("text/html", Listing("NEWVOL0000", "ROOTBOOK00", "FRESH00000", "NEWVOL0000"));
        http.Expect(BaseUrl + "NEWVOL0000").With(request => request.RequestUri!.Query.Length == 0).Respond("text/html", Book("New volume", 3));

        var result = await CreateScraper(http).Scrape(
            "ROOTBOOK00", "SERIES0000", [BaseUrl + "ROOTBOOK00", "FRESH00000"], CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Volumes.Single().Volume, Is.EqualTo(3));
            Assert.That(result.Issue, Is.Null);
        });
        http.VerifyNoOutstandingExpectation();
    }

    /// <summary>Stop immediately on a rate limit and keep completed details.</summary>
    /// <param name="header">The Retry-After format.</param>
    /// <returns>The test task.</returns>
    [TestCase("date")]
    [TestCase("seconds")]
    [TestCase("missing")]
    public async Task Scrape_StopsAtRateLimit(string header)
    {
        using var http = new MockHttpMessageHandler();
        http.Expect(BaseUrl + "ROOTBOOK00").With(request => request.RequestUri!.Query.Length == 0).Respond("text/html", "<div id='cardContextDataContainer' data-series-asin='SERIES0000'></div>");
        http.Expect(BaseUrl + "SERIES0000").WithExactQueryString("pageSize=50").Respond("text/html", Listing("NEWVOL0000", "LIMIT00000", "LATER00000"));
        http.Expect(BaseUrl + "NEWVOL0000").With(request => request.RequestUri!.Query.Length == 0).Respond("text/html", Book("New volume", 2));
        var now = DateTimeOffset.UtcNow;
        http.Expect(BaseUrl + "LIMIT00000").Respond(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = header switch
            {
                "date" => new RetryConditionHeaderValue(now.AddMinutes(5)),
                "seconds" => new RetryConditionHeaderValue(TimeSpan.FromMinutes(5)),
                _ => null,
            };
            return response;
        });

        var result = await CreateScraper(http).Scrape("ROOTBOOK00", null, [], CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Volumes.Single().Title, Is.EqualTo("New volume"));
            Assert.That(result.Issue?.Outcome, Is.EqualTo("deferred"));
            Assert.That(result.Issue?.RetryAt, Is.EqualTo(now.AddMinutes(header == "missing" ? 60 : 5)).Within(2).Seconds);
        });
        http.VerifyNoOutstandingExpectation();
    }

    /// <summary>Stop on a provider block even without a Retry-After header.</summary>
    /// <param name="status">HTTP response code.</param>
    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.ServiceUnavailable)]
    [TestCase(HttpStatusCode.OK)]
    public void Scrape_DefersBlockedRequests(HttpStatusCode status)
    {
        using var http = new MockHttpMessageHandler();
        http.Expect(BaseUrl + "SERIES0000").WithExactQueryString("pageSize=50").Respond(status, "text/html", status == HttpStatusCode.OK
            ? "Click the button below to continue shopping"
            : string.Empty);

        var blocked = Assert.ThrowsAsync<WatchlistProviderDeferredException>(() =>
            CreateScraper(http).Scrape("ROOTBOOK00", "SERIES0000", [], CancellationToken.None));
        Assert.That(blocked!.RetryAt, Is.EqualTo(DateTimeOffset.UtcNow.AddHours(1)).Within(2).Seconds);
    }

    /// <summary>Do not treat an empty response as a successful check.</summary>
    [Test]
    public void Scrape_RejectsEmptyListing()
    {
        using var http = new MockHttpMessageHandler();
        http.Expect(BaseUrl + "SERIES0000").WithExactQueryString("pageSize=50").Respond("text/html", string.Empty);
        Assert.ThrowsAsync<InvalidDataException>(() => CreateScraper(http).Scrape("ROOTBOOK00", "SERIES0000", [], CancellationToken.None));
    }

    private static AmazonScraper CreateScraper(MockHttpMessageHandler http)
    {
        var clients = Substitute.For<IHttpClientFactory>();
        clients.CreateClient("Watchlist").Returns(http.ToHttpClient());
        return new AmazonScraper(Testhelper.CreateMapper(), clients) { RequestSpacing = TimeSpan.Zero };
    }

    private static string Listing(params string[] ids) => string.Concat(ids.Select(id => $"<a class='itemBookTitle' href='/dp/{id}'>Volume</a>"));

    private static string Book(string title, int volume) =>
        $"<span id='productTitle'>{title}</span><div data-feature-name='seriesBulletWidget_EbooksBooks'><a href='/dp/SERIES0000'>Book {volume} of 6: Sample Series</a></div>";
}
