// <copyright file="ShelvesController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Shelf;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;
using Microsoft.AspNetCore.Mvc;

namespace KapitelShelf.Api.Controllers;

/// <summary>
/// Initializes a new instance of the <see cref="ShelvesController"/> class.
/// </summary>
/// <param name="logger">The logger.</param>
/// <param name="logic">The shelves logic.</param>
[ApiController]
[Route("shelves")]
public class ShelvesController(ILogger<ShelvesController> logger, IShelvesLogic logic) : ControllerBase
{
    private readonly ILogger<ShelvesController> logger = logger;

    private readonly IShelvesLogic logic = logic;

    /// <summary>
    /// Get the own and shared shelves of a user.
    /// </summary>
    /// <param name="userId">The id of the current user.</param>
    /// <param name="seriesId">Only get the shelves this series is on.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpGet]
    public async Task<ActionResult<List<ShelfDTO>>> GetShelves(Guid userId, Guid? seriesId = null)
    {
        try
        {
            return Ok(await this.logic.GetShelvesAsync(userId, seriesId));
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "fetching shelves");
        }
    }

    /// <summary>
    /// Get a shelf by its id.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpGet("{shelfId}")]
    public async Task<ActionResult<ShelfDTO>> GetShelfById(Guid shelfId, Guid userId)
    {
        try
        {
            var result = await this.logic.GetShelfByIdAsync(shelfId, userId);
            return result is null ? NotFound() : Ok(result);
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "fetching shelf");
        }
    }

    /// <summary>
    /// Create a shelf.
    /// </summary>
    /// <param name="userId">The id of the current user.</param>
    /// <param name="shelfDto">The shelf to create.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPost]
    public async Task<ActionResult<ShelfDTO>> CreateShelf([FromQuery] Guid userId, CreateOrUpdateShelfDTO shelfDto)
    {
        try
        {
            var shelf = await this.logic.CreateShelfAsync(userId, shelfDto);
            return shelf is null ? NotFound() : CreatedAtAction(nameof(CreateShelf), shelf);
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "creating shelf");
        }
    }

    /// <summary>
    /// Update a shelf. Only its owner can do this.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <param name="shelfDto">The updated shelf.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPut("{shelfId}")]
    public async Task<ActionResult<ShelfDTO>> UpdateShelf(Guid shelfId, [FromQuery] Guid userId, CreateOrUpdateShelfDTO shelfDto)
    {
        try
        {
            var result = await this.logic.UpdateShelfAsync(shelfId, userId, shelfDto);
            return result is null ? NotFound() : Ok(result);
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "updating shelf");
        }
    }

    /// <summary>
    /// Delete a shelf, but not its series. Only its owner can do this.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpDelete("{shelfId}")]
    public async Task<IActionResult> DeleteShelf(Guid shelfId, Guid userId)
    {
        try
        {
            var found = await this.logic.DeleteShelfAsync(shelfId, userId);
            return found ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "deleting shelf");
        }
    }

    /// <summary>
    /// Get the series of a shelf in their order on the shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <param name="page">The page number.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpGet("{shelfId}/series")]
    public async Task<ActionResult<PagedResult<SeriesDTO>>> GetShelfSeries(Guid shelfId, Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 24)
    {
        try
        {
            var result = await this.logic.GetSeriesAsync(shelfId, userId, page, pageSize);
            return result is null ? NotFound() : Ok(result);
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "fetching series of shelf");
        }
    }

    /// <summary>
    /// Add a series to the end of a shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="seriesId">The series id.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPut("{shelfId}/series/{seriesId}")]
    public async Task<IActionResult> AddSeriesToShelf(Guid shelfId, Guid seriesId, Guid userId)
    {
        try
        {
            var found = await this.logic.AddSeriesAsync(shelfId, userId, seriesId);
            return found ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "adding series to shelf");
        }
    }

    /// <summary>
    /// Remove a series from a shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="seriesId">The series id.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpDelete("{shelfId}/series/{seriesId}")]
    public async Task<IActionResult> RemoveSeriesFromShelf(Guid shelfId, Guid seriesId, Guid userId)
    {
        try
        {
            var found = await this.logic.RemoveSeriesAsync(shelfId, userId, seriesId);
            return found ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "removing series from shelf");
        }
    }

    /// <summary>
    /// Move a series to another position on the shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="seriesId">The series id.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <param name="position">The new position, starting at 0.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPut("{shelfId}/series/{seriesId}/position")]
    public async Task<IActionResult> MoveSeriesOnShelf(Guid shelfId, Guid seriesId, Guid userId, int position)
    {
        try
        {
            var found = await this.logic.MoveSeriesAsync(shelfId, userId, seriesId, position);
            return found ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "moving series on shelf");
        }
    }

    /// <summary>
    /// Share a shelf with another user. Only its owner can do this.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="memberId">The id of the user to share the shelf with.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPut("{shelfId}/members/{memberId}")]
    public async Task<IActionResult> AddShelfMember(Guid shelfId, Guid memberId, Guid userId)
    {
        try
        {
            var found = await this.logic.AddMemberAsync(shelfId, userId, memberId);
            return found ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "adding member to shelf");
        }
    }

    /// <summary>
    /// Remove a member from a shelf. The owner can remove everyone, members can only remove themselves.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="memberId">The id of the member to remove.</param>
    /// <param name="userId">The id of the current user.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpDelete("{shelfId}/members/{memberId}")]
    public async Task<IActionResult> RemoveShelfMember(Guid shelfId, Guid memberId, Guid userId)
    {
        try
        {
            var found = await this.logic.RemoveMemberAsync(shelfId, userId, memberId);
            return found ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            return this.HandleException(ex, "removing member from shelf");
        }
    }

    private ObjectResult HandleException(Exception exception, string operation)
    {
        switch (exception)
        {
            case ArgumentException:
                return BadRequest(new { error = exception.Message });

            case UnauthorizedAccessException:
                return StatusCode(403, new { error = exception.Message });

            case InvalidOperationException when exception.Message == StaticConstants.DuplicateExceptionKey:
                return Conflict(new { error = "You already have a shelf with this name." });

            default:
                this.logger.LogError(exception, "Error {Operation}", operation);
                return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }
}
