// <copyright file="TranslationLogicTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net;
using KapitelShelf.Api.DTOs.Translation;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Settings;
using NSubstitute;
using RichardSzalay.MockHttp;

namespace KapitelShelf.Api.Tests.Logic;

/// <summary>
/// Tests for the LibreTranslate integration.
/// </summary>
[TestFixture]
public class TranslationLogicTests
{
    private const string ProviderUrl = "https://translation.example/translate-service";

    /// <summary>
    /// Verifies that language names and supported targets are returned from the configured instance.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetLanguagesAsync_ReturnsProviderLanguagePairs()
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Get, ProviderUrl + "/languages")
            .Respond("application/json", """[{"code":"en","name":"English","targets":["de","ru"]}]""");

        var (status, languages) = await CreateLogic(provider).GetLanguagesAsync(CancellationToken.None);

        Assert.That(languages, Has.Length.EqualTo(1));
        var language = languages![0];
        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(language.Code, Is.EqualTo("en"));
            Assert.That(language.Name, Is.EqualTo("English"));
            Assert.That(language.Targets, Is.EquivalentTo(["de", "ru"]));
        });
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that a provider outage is surfaced as unavailable.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetLanguagesAsync_ReturnsUnavailableWhenProviderFails()
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Get, ProviderUrl + "/languages")
            .Respond(HttpStatusCode.InternalServerError);

        var (status, languages) = await CreateLogic(provider).GetLanguagesAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That(languages, Is.Null);
        });
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that unusable provider URLs disable translation without making HTTP requests.
    /// </summary>
    /// <param name="baseUrl">The unusable provider URL.</param>
    /// <returns>A task.</returns>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("ftp://translation.example")]
    public async Task UnconfiguredProvider_ReturnsEmptyLanguagesAndRejectsTranslation(string? baseUrl)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        var logic = new TranslationLogic(
            new KapitelShelfSettings { Translation = new TranslationSettings { BaseUrl = baseUrl } },
            factory);

        var languages = await logic.GetLanguagesAsync(CancellationToken.None);
        var translation = await logic.TranslateAsync(new TranslationRequest("book", "en", "de"), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(languages.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(languages.Languages, Is.Empty);
            Assert.That(translation.Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That(translation.Translation, Is.Null);
        });
        factory.DidNotReceiveWithAnyArgs().CreateClient(default!);
    }

    /// <summary>
    /// Verifies the outgoing translation request and the returned translation and detected language.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TranslateAsync_SendsTrimmedTextAndReturnsDetectedLanguage()
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Post, ProviderUrl + "/translate")
            .WithContent("""{"q":"book","source":"auto","target":"de","format":"text","api_key":"test-key"}""")
            .Respond("application/json", """{"translatedText":"Buch","detectedLanguage":{"language":"en","confidence":95}}""");

        var (status, translation) = await CreateLogic(provider, "test-key")
            .TranslateAsync(new TranslationRequest("  book  ", "auto", "de"), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(translation?.TranslatedText, Is.EqualTo("Buch"));
            Assert.That(translation?.DetectedLanguage?.Language, Is.EqualTo("en"));
        });
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that invalid selections and language pairs are rejected locally.
    /// </summary>
    /// <param name="text">The selected text.</param>
    /// <param name="source">The source language.</param>
    /// <param name="target">The target language.</param>
    /// <returns>A task.</returns>
    [TestCase("  ", "en", "de")]
    [TestCase("book", "en", "en")]
    [TestCase("book", "en", "auto")]
    public async Task TranslateAsync_RejectsInvalidRequestBeforeCallingProvider(string text, string source, string target)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        var logic = new TranslationLogic(
            new KapitelShelfSettings { Translation = new TranslationSettings { BaseUrl = ProviderUrl } },
            factory);

        var result = await logic.TranslateAsync(new TranslationRequest(text, source, target), CancellationToken.None);

        Assert.That(result, Is.EqualTo((HttpStatusCode.BadRequest, (TranslationResult?)null)));
        factory.DidNotReceiveWithAnyArgs().CreateClient(default!);
    }

    /// <summary>
    /// Verifies that provider HTTP failures are mapped to the translation API statuses.
    /// </summary>
    /// <param name="providerStatus">The provider status.</param>
    /// <param name="expectedStatus">The expected API status.</param>
    /// <returns>A task.</returns>
    [TestCase(HttpStatusCode.BadRequest, HttpStatusCode.BadRequest)]
    [TestCase(HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests)]
    [TestCase(HttpStatusCode.InternalServerError, HttpStatusCode.BadGateway)]
    public async Task TranslateAsync_MapsProviderStatus(HttpStatusCode providerStatus, HttpStatusCode expectedStatus)
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Post, ProviderUrl + "/translate").Respond(providerStatus);

        var result = await CreateLogic(provider)
            .TranslateAsync(new TranslationRequest("book", "en", "de"), CancellationToken.None);

        Assert.That(result, Is.EqualTo((expectedStatus, (TranslationResult?)null)));
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that invalid or empty provider responses produce an error.
    /// </summary>
    /// <param name="body">The provider response body.</param>
    /// <param name="expectedStatus">The expected API status.</param>
    /// <returns>A task.</returns>
    [TestCase("invalid JSON", HttpStatusCode.ServiceUnavailable)]
    [TestCase("""{"translatedText":" "}""", HttpStatusCode.BadGateway)]
    public async Task TranslateAsync_RejectsInvalidProviderResponse(string body, HttpStatusCode expectedStatus)
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Post, ProviderUrl + "/translate").Respond("application/json", body);

        var result = await CreateLogic(provider)
            .TranslateAsync(new TranslationRequest("book", "en", "de"), CancellationToken.None);

        Assert.That(result, Is.EqualTo((expectedStatus, (TranslationResult?)null)));
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that only the configured dictionary endpoint supplies the edition list.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetMeaningLanguagesAsync_ReturnsInstalledEditions()
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Get, ProviderUrl + "/v1/editions")
            .Respond("application/json", """{"editions":["en","de","ru"]}""");

        var (status, languages) = await CreateLogic(provider, dictionaryBaseUrl: ProviderUrl)
            .GetMeaningLanguagesAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(languages, Is.EquivalentTo(["en", "de", "ru"]));
        });
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that glossary results are deduplicated and retain their part of speech.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetMeaningAsync_ReturnsDefinitionsForTheSelectedLanguage()
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Get, ProviderUrl + "/v1/de/word/ging/definitions")
            .WithQueryString("lang", "de")
            .Respond("application/json", """{"definitions":[{"pos":"verb","senses":[{"glosses":["Vergangenheitsform von gehen","Vergangenheitsform von gehen"," "]}]}]}""");

        var (status, meanings) = await CreateLogic(provider, dictionaryBaseUrl: ProviderUrl)
            .GetMeaningAsync(new MeaningRequest { Word = " ging ", Language = "de" }, CancellationToken.None);

        Assert.That(meanings, Has.Length.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(meanings![0].PartOfSpeech, Is.EqualTo("verb"));
            Assert.That(meanings![0].Definition, Is.EqualTo("Vergangenheitsform von gehen"));
        });
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that a missing word gives an empty result.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetMeaningAsync_ReturnsEmptyForMissingWord()
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Get, ProviderUrl + "/v1/en/word/missing/definitions")
            .WithQueryString("lang", "en")
            .Respond(HttpStatusCode.NotFound);

        var (status, meanings) = await CreateLogic(provider, dictionaryBaseUrl: ProviderUrl)
            .GetMeaningAsync(new MeaningRequest { Word = "missing", Language = "en" }, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(meanings, Is.Empty);
        });
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that dictionary lookups without a configured instance stay local.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetMeaningAsync_RequiresDictionaryConfiguration()
    {
        var factory = Substitute.For<IHttpClientFactory>();
        var logic = new TranslationLogic(
            new KapitelShelfSettings { Translation = new TranslationSettings { BaseUrl = ProviderUrl } },
            factory);

        var (status, meanings) = await logic.GetMeaningAsync(
            new MeaningRequest { Word = "book", Language = "en" },
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That(meanings, Is.Null);
        });
        factory.DidNotReceiveWithAnyArgs().CreateClient(default!);
    }

    /// <summary>
    /// Verifies detection selects the highest-confidence language and only queries an installed edition.
    /// </summary>
    /// <param name="detectedLanguage">The highest-confidence language code.</param>
    /// <param name="expectedCount">The number of returned definitions.</param>
    /// <returns>A task.</returns>
    [TestCase("de-DE", 1)]
    [TestCase("ru", 0)]
    public async Task GetMeaningAsync_AutoDetectsOnlyInstalledEditions(string detectedLanguage, int expectedCount)
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Get, ProviderUrl + "/v1/editions")
            .Respond("application/json", """{"editions":["en","de"]}""");
        provider.Expect(HttpMethod.Post, ProviderUrl + "/detect")
            .WithContent("""{"q":"ging","api_key":"test-key"}""")
            .Respond("application/json", $$"""[{"language":"en","confidence":10},{"language":"{{detectedLanguage}}","confidence":90}]""");
        if (expectedCount > 0)
        {
            provider.Expect(HttpMethod.Get, ProviderUrl + "/v1/de/word/ging/definitions")
                .WithQueryString("lang", "de")
                .Respond("application/json", """{"definitions":[{"pos":"verb","senses":[{"glosses":["Vergangenheitsform von gehen"]}]}]}""");
        }

        var (status, meanings) = await CreateLogic(provider, "test-key", ProviderUrl)
            .GetMeaningAsync(new MeaningRequest { Word = "ging", Language = "auto" }, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(meanings, Has.Length.EqualTo(expectedCount));
        });
        provider.VerifyNoOutstandingExpectation();
    }

    /// <summary>
    /// Verifies that auto mode can use the default dictionary without a translation provider.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetMeaningAsync_AutoUsesDefaultEditionWithoutLibreTranslate()
    {
        using var provider = new MockHttpMessageHandler();
        provider.Expect(HttpMethod.Get, ProviderUrl + "/v1/editions")
            .Respond("application/json", """{"editions":["de","en"]}""");
        provider.Expect(HttpMethod.Get, ProviderUrl + "/v1/en/word/book/definitions")
            .WithQueryString("lang", "en")
            .Respond("application/json", """{"definitions":[{"pos":"noun","senses":[{"glosses":["A bound set of pages"]}]}]}""");

        var (status, meanings) = await CreateLogic(provider, dictionaryBaseUrl: ProviderUrl, translationBaseUrl: null)
            .GetMeaningAsync(new MeaningRequest { Word = "book", Language = "auto" }, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(meanings?.Single().Definition, Is.EqualTo("A bound set of pages"));
        });
        provider.VerifyNoOutstandingExpectation();
    }

    private static TranslationLogic CreateLogic(MockHttpMessageHandler provider, string? apiKey = null, string? dictionaryBaseUrl = null, string? translationBaseUrl = ProviderUrl + "/")
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(provider, disposeHandler: false));
        var settings = new KapitelShelfSettings
        {
            Translation = new TranslationSettings
            {
                BaseUrl = translationBaseUrl,
                ApiKey = apiKey,
                DictionaryBaseUrl = dictionaryBaseUrl,
            },
        };

        return new TranslationLogic(settings, factory);
    }
}
