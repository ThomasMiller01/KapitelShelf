// <copyright file="WatchlistController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Watchlist;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Tasks.Watchlist;
using Microsoft.AspNetCore.Mvc;
using Quartz;

namespace KapitelShelf.Api.Controllers;

/// <summary>
/// Initializes a new instance of the <see cref="WatchlistController"/> class.
/// </summary>
/// <param name="logger">The logger.</param>
/// <param name="logic">The watchlist logic.</param>
/// <param name="schedulerFactory">The task scheduler factory.</param>
[ApiController]
[Route("watchlist")]
public class WatchlistController(
    ILogger<WatchlistController> logger,
    IWatchlistLogic logic,
    ISchedulerFactory schedulerFactory) : ControllerBase
{
    private readonly ILogger<WatchlistController> logger = logger;

    private readonly IWatchlistLogic logic = logic;

    private readonly ISchedulerFactory schedulerFactory = schedulerFactory;

    /// <summary>Queue one immediate watchlist refresh.</summary>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>Accepted, including when a refresh is already pending.</returns>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var scheduler = await this.schedulerFactory.GetScheduler(cancellationToken);
        var running = await scheduler.QueryFireInstances(new FireInstanceQuery { Job = UpdateWatchlists.Key }, cancellationToken);
        if (!running.Items.Any(run => run.TriggerKey.Equals(UpdateWatchlists.ManualTrigger)))
        {
            var trigger = TriggerBuilder.Create()
                .WithIdentity(UpdateWatchlists.ManualTrigger)
                .ForJob(UpdateWatchlists.Key)
                .StartNow()
                .Build();

            try
            {
                await scheduler.ScheduleJob(trigger, cancellationToken: cancellationToken);
            }
            catch (ObjectAlreadyExistsException)
            {
                // Concurrent clicks share the same one-shot trigger.
            }
        }

        return Accepted();
    }

    /// <summary>
    /// Get the watchlists of a user.
    /// </summary>
    /// <param name="userId">The id of the user.</param>
    /// <returns>A <see cref="Task{ActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpGet]
    public async Task<ActionResult<List<WatchlistDTO>>> GetWatchlistByUser(Guid userId)
    {
        try
        {
            var seriesWatchlist = await this.logic.GetWatchlistAsync(userId);
            return Ok(seriesWatchlist);
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error fetching series watchlists of user '{UserId}'", userId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Check, if this series is on the watchlist.
    /// </summary>
    /// <param name="seriesId">The series id.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpGet("series/{seriesId}/iswatched")]
    public async Task<ActionResult<bool>> IsSeriesOnWatchlist(Guid seriesId, Guid userId)
    {
        try
        {
            var isOnWatchlist = await this.logic.IsOnWatchlist(seriesId, userId);
            return Ok(isOnWatchlist);
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error checking if series with Id: {SeriesId} is on the watchlist", seriesId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Add a series to the watchlist.
    /// </summary>
    /// <param name="seriesId">The series id.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpPut("series/{seriesId}/watch")]
    public async Task<IActionResult> AddSeriesToWatchlist(Guid seriesId, Guid userId)
    {
        try
        {
            var seriesWatchlist = await this.logic.AddToWatchlist(seriesId, userId);
            if (seriesWatchlist is null)
            {
                return NotFound();
            }

            try
            {
                var scheduler = await schedulerFactory.GetScheduler();
                await UpdateWatchlists.Schedule(scheduler, seriesId: seriesId);
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "Unable to queue the initial watchlist update for series {SeriesId}", seriesId);
            }

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error adding series with Id: {SeriesId} to the watchlist", seriesId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Remove a series from the watchlist.
    /// </summary>
    /// <param name="seriesId">The series id.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>A <see cref="Task{IActionResult}"/> representing the result of the asynchronous operation.</returns>
    [HttpDelete("series/{seriesId}/watch")]
    public async Task<IActionResult> RemoveSeriesFromWatchlist(Guid seriesId, Guid userId)
    {
        try
        {
            var seriesWatchlist = await this.logic.RemoveFromWatchlist(seriesId, userId);
            if (seriesWatchlist is null)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error removing series with Id: {SeriesId} from the watchlist", seriesId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Add a watchlist result to the library.
    /// </summary>
    /// <param name="resultId">The result id.</param>
    /// <param name="userId">The profile whose library receives the book.</param>
    /// <returns>Created with the new book, or Ok with the existing book if it was only added to the library.</returns>
    [HttpPut("result/{resultId}/library")]
    public async Task<ActionResult<BookDTO>> AddWatchlistResultToLibrary(Guid resultId, Guid? userId = null)
    {
        try
        {
            var (bookDto, alreadyExisted) = await this.logic.AddResultToLibrary(resultId, userId);
            if (bookDto is null)
            {
                return NotFound();
            }

            return alreadyExisted
                ? Ok(bookDto)
                : CreatedAtAction(nameof(AddWatchlistResultToLibrary), bookDto);
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Error adding result with Id: {SeriesId} to the library", resultId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }
}
