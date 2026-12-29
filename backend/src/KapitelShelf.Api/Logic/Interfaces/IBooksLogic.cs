// <copyright file="IBooksLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Reader;
using KapitelShelf.Api.Logic.Exceptions;

namespace KapitelShelf.Api.Logic.Interfaces;

/// <summary>
/// Interface for the books logic.
/// </summary>
public interface IBooksLogic
{
    /// <summary>
    /// Retrieves all books.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation. The task result contains a list of <see cref="BookDTO"/>.</returns>
    [Obsolete("Use GetBooksAsync() instead", false)]
    Task<IList<BookDTO>> GetBooksAsyncDeprecated();

    /// <summary>
    /// Retrieves all books.
    /// </summary>
    /// <param name="page">The page to get.</param>
    /// <param name="pageSize">The size of the pages.</param>
    /// <param name="sortBy">Sort the books by this field.</param>
    /// <param name="sortDir">Sort the books in this direction.</param>
    /// <param name="filter">Filter the books.</param>
    /// <param name="libraryUserId">Only include books in the library of this profile, or null for all books.</param>
    /// <param name="missing">Only include books that are missing at least one of these, or null for all books.</param>
    /// <param name="metadata">Only include books with this metadata, or null for all books.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a list of <see cref="BookDTO"/>.</returns>
    Task<PagedResult<BookDTO>> GetBooksAsync(int page, int pageSize, BookSortByDTO sortBy, SortDirectionDTO sortDir, string? filter, Guid? libraryUserId = null, IReadOnlyCollection<MissingMetadataDTO>? missing = null, BookMetadataFilterDTO? metadata = null);

    /// <summary>
    /// Retrieves a book by its id.
    /// </summary>
    /// <param name="bookId">The id of the book.</param>
    /// <param name="userId">The id of the user that is accessing this book.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="BookDTO"/> if found; otherwise, <c>null</c>.</returns>
    Task<BookDTO?> GetBookByIdAsync(Guid bookId, Guid? userId = null);

    /// <summary>
    /// Search all books by search term.
    /// </summary>
    /// <param name="searchterm">The search term.</param>
    /// <param name="page">The page to get.</param>
    /// <param name="pageSize">The size of the pages.</param>
    /// <param name="libraryUserId">Only include books in the library of this profile, or null for all books.</param>
    /// <returns>A <see cref="Task{IList}"/> representing the result of the asynchronous operation.</returns>
    Task<PagedResult<BookDTO>> Search(string searchterm, int page, int pageSize, Guid? libraryUserId = null);

    /// <summary>
    /// Creates a new book.
    /// </summary>
    /// <param name="createBookDTO">The dto containing information for the new book.</param>
    /// <param name="allowDuplicate">Create the book, even if it already exists.</param>
    /// <param name="userId">The profile whose library receives the book.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the created <see cref="BookDTO"/>; otherwise, <c>null</c> if creation failed.</returns>
    /// <exception cref="DuplicateBookException">The book already exists.</exception>
    Task<BookDTO?> CreateBookAsync(CreateBookDTO createBookDTO, bool allowDuplicate = false, Guid? userId = null);

    /// <summary>
    /// Delete books in bulk.
    /// </summary>
    /// <param name="bookIdsToDelete">The book ids to delete.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task DeleteBooksAsync(List<Guid> bookIdsToDelete);

    /// <summary>
    /// Updates an existing book.
    /// </summary>
    /// <param name="bookId">The id of the book to update.</param>
    /// <param name="bookDto">The dto containing updated book information.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the updated <see cref="BookDTO"/>; otherwise, <c>null</c> if the book was not found.</returns>
    Task<BookDTO?> UpdateBookAsync(Guid bookId, BookDTO bookDto);

    /// <summary>
    /// Edit only some metadata of one or more books. A book that fails does not affect the others.
    /// </summary>
    /// <param name="edits">The validated edits.</param>
    /// <param name="preview">Whether to only return what would change, without saving it.</param>
    /// <returns>The edited and failed books.</returns>
    Task<BookEditsResultDTO> EditBooksAsync(IReadOnlyList<BookEditDTO> edits, bool preview = false);

    /// <summary>
    /// Deletes a book by its id.
    /// </summary>
    /// <param name="bookId">The id of the book to delete.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the deleted <see cref="BookDTO"/>; otherwise, <c>null</c> if the book was not found.</returns>
    Task<BookDTO?> DeleteBookAsync(Guid bookId);

    /// <summary>
    /// Imports a book from a file.
    /// </summary>
    /// <param name="file">The file containing the book to import.</param>
    /// <param name="userId">The profile whose library receives the book. An existing book is only added to the library if this is set.</param>
    /// <param name="duplicateHandling">What to do when the book already exists with another file.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="ImportResultDTO"/>.</returns>
    /// <remarks>If the book already exists without a file, the file is always added to the existing book.</remarks>
    Task<ImportResultDTO> ImportBookAsync(IFormFile file, Guid? userId = null, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting);

    /// <summary>
    /// Imports a book from an asin.
    /// </summary>
    /// <param name="asin">The asin of the book to import.</param>
    /// <param name="userId">The profile whose library receives the book. An existing book is only added to the library if this is set.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="ImportResultDTO"/>.</returns>
    Task<ImportResultDTO?> ImportBookFromAsinAsync(string asin, Guid? userId = null);

    /// <summary>
    /// Adds the series of an existing book to the library of a profile.
    /// </summary>
    /// <param name="bookId">The book id.</param>
    /// <param name="userId">The profile id.</param>
    /// <returns>False if the book or the profile was not found, otherwise true.</returns>
    Task<bool> AddToLibraryAsync(Guid bookId, Guid userId);

    /// <summary>
    /// Deletes all files associated with a book.
    /// </summary>
    /// <param name="bookId">The id of the book whose files should be deleted.</param>
    void DeleteFiles(Guid bookId);

    /// <summary>
    /// Check if the passed file is already imported as a book.
    /// </summary>
    /// <param name="file">The file to check.</param>
    /// <returns>True if the file is already imported, otherwise false.</returns>
    Task<bool> BookFileExists(IFormFile file);

    /// <summary>
    /// Cleans up the database by removing orphaned entities such as authors, series, categories, tags, locations, and files.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task CleanupDatabase();

    /// <summary>
    /// Generate categories and tags for a book using AI.
    /// </summary>
    /// <param name="bookId">The book id.</param>
    /// <returns>The generated categories and tags result.</returns>
    Task<AiGenerateCategoriesTagsResultDTO?> AiGenerateCategoriesTags(Guid bookId);

    /// <summary>
    /// Mark a book as reading.
    /// </summary>
    /// <param name="bookId">The book id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="readingLocation">The reading location.</param>
    /// <returns>A task.</returns>
    Task<ReadingBookDTO?> MarkBookAsReading(Guid bookId, Guid? userId, ReadingLocationDTO? readingLocation);
}
