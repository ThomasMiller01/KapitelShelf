// <copyright file="TranslationController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Translation;
using KapitelShelf.Api.Logic;
using Microsoft.AspNetCore.Mvc;

namespace KapitelShelf.Api.Controllers;

/// <summary>
/// Provides text translation.
/// </summary>
/// <param name="logic">The translation logic.</param>
[ApiController]
[Route("translation")]
[RequestSizeLimit(8192)]
public class TranslationController(TranslationLogic logic) : ControllerBase
{
    /// <summary>
    /// Gets the languages supported by the configured provider.
    /// </summary>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The supported languages, or an empty list when translation is disabled.</returns>
    [HttpGet("languages")]
    public async Task<ActionResult<TranslationLanguage[]>> GetLanguages(CancellationToken cancellationToken)
    {
        var (status, languages) = await logic.GetLanguagesAsync(cancellationToken);
        return languages is null ? StatusCode((int)status) : Ok(languages);
    }

    /// <summary>
    /// Translates text.
    /// </summary>
    /// <param name="request">The text and language pair.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The translated text.</returns>
    [HttpPost]
    public async Task<ActionResult<TranslationResult>> Translate(TranslationRequest request, CancellationToken cancellationToken)
    {
        var (status, translation) = await logic.TranslateAsync(request, cancellationToken);
        return translation is null ? StatusCode((int)status) : Ok(translation);
    }
}
