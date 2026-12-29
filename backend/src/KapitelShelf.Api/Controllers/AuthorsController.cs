// <copyright file="AuthorsController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;
using Microsoft.AspNetCore.Mvc;

namespace KapitelShelf.Api.Controllers;

/// <summary>
/// Initializes a new instance of the <see cref="AuthorsController"/> class.
/// </summary>
/// <param name="logger">The logger.</param>
/// <param name="logic">The authors logic.</param>
[ApiController]
[Route("authors")]
public class AuthorsController(ILogger<AuthorsController> logger, IAuthorsLogic logic) : ControllerBase
{
    private readonly ILogger<AuthorsController> logger = logger;

    private readonly IAuthorsLogic logic = logic;

    /// <summary>
    /// Fetch all authors.
    /// </summary>
    /// <param name="page">The page number.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="sortBy">Sort the authors by this field.</param>
    /// <param name="sortDir">Sort the authors in this direction.</param>
    /// <param name="filter">Filter the authors.</param>
    /// <param name="libraryUserId">Only include books in the library of this profile, or null for all books.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpGet]
    public async Task<ActionResult<PagedResult<AuthorDTO>>> GetAuthors(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 24,
        [FromQuery] AuthorSortByDTO sortBy = AuthorSortByDTO.Default,
        [FromQuery] SortDirectionDTO sortDir = SortDirectionDTO.Desc,
        [FromQuery] string? filter = null,
        [FromQuery] Guid? libraryUserId = null)
    {
        try
        {
            var series = await this.logic.GetAuthorsAsync(page, pageSize, sortBy, sortDir, filter, libraryUserId);
            return Ok(series);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error fetching authors");
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Delete authors in bulk.
    /// </summary>
    /// <param name="authorIdsToDelete">The author ids to delete.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpDelete]
    public async Task<IActionResult> DeleteBulk(List<Guid> authorIdsToDelete)
    {
        try
        {
            await this.logic.DeleteAuthorsAsync(authorIdsToDelete);
            return NoContent();
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error deleting authors with ids: {Ids}", authorIdsToDelete);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Autocomplete the book author.
    /// </summary>
    /// <param name="partialAuthor">The partial author.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpGet("autocomplete")]
    public async Task<ActionResult<List<string>>> AutocompleteAuthor(string? partialAuthor)
    {
        try
        {
            var autocompleteResult = await this.logic.AutocompleteAsync(partialAuthor);
            return Ok(autocompleteResult);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error getting author for autocomplete");
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Update a author.
    /// </summary>
    /// <param name="authorId">The id of the author to update.</param>
    /// <param name="author">The updated author.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPut("{authorId}")]
    public async Task<IActionResult> UpdateAuthor(Guid authorId, AuthorDTO author)
    {
        try
        {
            var updatedAuthor = await this.logic.UpdateAuthorAsync(authorId, author);
            if (updatedAuthor is null)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (InvalidOperationException ex) when (ex.Message == StaticConstants.DuplicateExceptionKey)
        {
            return Conflict(new { error = "An author with this name already exists." });
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error updating author with Id: {AuthorId}", authorId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Merge all source authors into the target author.
    /// </summary>
    /// <param name="authorId">The target author id.</param>
    /// <param name="sourceAuthorIds">The source author ids.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPut("{authorId}/merge")]
    public async Task<IActionResult> MergeAuthorsBulk(Guid authorId, List<Guid> sourceAuthorIds)
    {
        try
        {
            await this.logic.MergeAuthors(authorId, sourceAuthorIds);

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error merging multiple authors into author with Id: {AuthorId}", authorId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }
}
