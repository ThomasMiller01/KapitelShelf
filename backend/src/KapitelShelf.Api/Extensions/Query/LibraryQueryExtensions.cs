// <copyright file="LibraryQueryExtensions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data.Models;

namespace KapitelShelf.Api.Extensions.Query;

/// <summary>
/// Extension methods for queries of the library of a profile.
/// </summary>
public static class LibraryQueryExtensions
{
    /// <summary>
    /// Only keep books that are in the library of a profile.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="libraryUserId">The profile, or null for all books.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<BookSearchView> InLibrary(this IQueryable<BookSearchView> query, Guid? libraryUserId) =>
        libraryUserId is null
            ? query
            : query.Where(x => x.BookModel!.Series!.Libraries.Any(l => l.UserId == libraryUserId));

    /// <summary>
    /// Only keep series that are in the library of a profile.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="libraryUserId">The profile, or null for all books.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<SeriesModel> InLibrary(this IQueryable<SeriesModel> query, Guid? libraryUserId) =>
        libraryUserId is null
            ? query
            : query.Where(x => x.Libraries.Any(l => l.UserId == libraryUserId));

    /// <summary>
    /// Only keep authors with at least one book in the library of a profile.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="libraryUserId">The profile, or null for all authors.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<AuthorModel> InLibrary(this IQueryable<AuthorModel> query, Guid? libraryUserId) =>
        libraryUserId is null
            ? query
            : query.Where(x => x.Books.Any(b => b.Book.Series!.Libraries.Any(l => l.UserId == libraryUserId)));

    /// <summary>
    /// Only keep categories with at least one book in the library of a profile.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="libraryUserId">The profile, or null for all categories.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<CategoryModel> InLibrary(this IQueryable<CategoryModel> query, Guid? libraryUserId) =>
        libraryUserId is null
            ? query
            : query.Where(x => x.Books.Any(b => b.Book.Series!.Libraries.Any(l => l.UserId == libraryUserId)));

    /// <summary>
    /// Only keep tags with at least one book in the library of a profile.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="libraryUserId">The profile, or null for all tags.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TagModel> InLibrary(this IQueryable<TagModel> query, Guid? libraryUserId) =>
        libraryUserId is null
            ? query
            : query.Where(x => x.Books.Any(b => b.Book.Series!.Libraries.Any(l => l.UserId == libraryUserId)));
}
