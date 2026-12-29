// <copyright file="SearchQueryExtensions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Data.Extensions;
using KapitelShelf.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Extensions.Query;

/// <summary>
/// Extension methods for search queries.
/// </summary>
public static class SearchQueryExtensions
{
    /// <summary>
    /// Filter by searchterm query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="searchterm">The searchterm.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<BookSearchView> FilterBySearchtermQuery(this IQueryable<BookSearchView> query, string? searchterm)
    {
        if (searchterm is null)
        {
            return query;
        }

        return query.Where(x =>

                // full-text search
                x.SearchVector.Matches(EF.Functions.PlainToTsQuery("english", searchterm)) ||

                // partial matches
                EF.Functions.ILike(x.SearchText, $"%{searchterm}%") ||

                // trigram fuzzy match
                PgTrgmExtensions.Similarity(x.SearchText, searchterm) > 0.2);
    }

    /// <summary>
    /// Sort by searchterm query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="searchterm">The searchterm.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<BookSearchView> SortBySearchtermQuery(this IQueryable<BookSearchView> query, string? searchterm)
    {
        if (searchterm is null)
        {
            return query;
        }

        return query.OrderByDescending(x =>

                // full-text search
                (x.SearchVector.Rank(EF.Functions.PlainToTsQuery("english", searchterm)) * 1.0f) +

                // partial matches

                // boost for title matches
                (EF.Functions.ILike(x.Title, $"%{searchterm}%") ? 0.5f : 0.0f) +

                // soft boost for substring matches
                (EF.Functions.ILike(x.SearchText, $"%{searchterm}%") ? 0.1f : 0.0f) +

                // trigram fuzzy match
                ((float)PgTrgmExtensions.Similarity(x.SearchText, searchterm) * 0.3f));
    }

    /// <summary>
    /// Apply sorting to the books.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="sortBy">Sort the books by this field.</param>
    /// <param name="sortDir">Sort the books in this direction.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<BookSearchView> ApplySorting(this IQueryable<BookSearchView> query, BookSortByDTO sortBy, SortDirectionDTO sortDir)
    {
        return (sortBy, sortDir) switch
        {
            // Title
            (BookSortByDTO.Title, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.Title)
                    .ThenBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Title, SortDirectionDTO.Desc) =>
                query.OrderByDescending(x => x.Title)
                    .ThenByDescending(x => x.BookModel!.UpdatedAt),

            // Author
            (BookSortByDTO.Author, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.MainAuthorName)
                     .ThenBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Author, SortDirectionDTO.Desc) =>
                query.OrderByDescending(x => x.MainAuthorName)
                     .ThenByDescending(x => x.BookModel!.UpdatedAt),

            // Series
            (BookSortByDTO.Series, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.SeriesName)
                     .ThenBy(x => x.BookModel!.SeriesNumber)
                     .ThenBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Series, SortDirectionDTO.Desc) =>
                query.OrderByDescending(x => x.SeriesName)
                     .ThenByDescending(x => x.BookModel!.SeriesNumber)
                     .ThenByDescending(x => x.BookModel!.UpdatedAt),

            // Volume
            (BookSortByDTO.Volume, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.BookModel!.SeriesNumber)
                    .ThenBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Volume, SortDirectionDTO.Desc) =>
                query.OrderByDescending(x => x.BookModel!.SeriesNumber)
                    .ThenByDescending(x => x.BookModel!.UpdatedAt),

            // Pages
            (BookSortByDTO.Pages, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.BookModel!.PageNumber)
                    .ThenBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Pages, SortDirectionDTO.Desc) =>
                query.OrderBy(x => x.BookModel!.PageNumber == null) // books without pages always at the bottom
                    .ThenByDescending(x => x.BookModel!.PageNumber)
                    .ThenByDescending(x => x.BookModel!.UpdatedAt),

            // Release
            (BookSortByDTO.Release, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.BookModel!.ReleaseDate)
                    .ThenBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Release, SortDirectionDTO.Desc) =>
                query.OrderBy(x => x.BookModel!.ReleaseDate == null) // books without release date always at the bottom
                    .ThenByDescending(x => x.BookModel!.ReleaseDate)
                    .ThenByDescending(x => x.BookModel!.UpdatedAt),

            // Rating
            (BookSortByDTO.Rating, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.BookModel!.UserMetadata.Any(um => um.Rating.HasValue) ? 0 : 1) // books without rating always at the bottom

                    .ThenBy(x => x.BookModel!.UserMetadata
                        .Where(y => y.Rating.HasValue)
                        .Average(y => y.Rating))
                     .ThenBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Rating, SortDirectionDTO.Desc) =>
                query.OrderBy(x => x.BookModel!.UserMetadata.Any(um => um.Rating.HasValue) ? 0 : 1) // books without rating always at the bottom

                    .ThenByDescending(x => x.BookModel!.UserMetadata
                        .Where(y => y.Rating.HasValue)
                        .Average(y => y.Rating))
                     .ThenBy(x => x.BookModel!.UpdatedAt),

            // Default
            (BookSortByDTO.Default, SortDirectionDTO.Asc) =>
                query.OrderBy(x => x.BookModel!.UpdatedAt),

            (BookSortByDTO.Default, SortDirectionDTO.Desc) =>
                query.OrderByDescending(x => x.BookModel!.UpdatedAt),

            _ => query.OrderBy(x => x.Title)
                    .ThenBy(x => x.BookModel!.UpdatedAt),
        };
    }

    /// <summary>
    /// Only keep books that are missing at least one of the given metadata.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="missing">The metadata, or null or empty for all books.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<BookSearchView> FilterByMissingMetadata(this IQueryable<BookSearchView> query, IReadOnlyCollection<MissingMetadataDTO>? missing)
    {
        if (missing is null || missing.Count == 0)
        {
            return query;
        }

        var category = missing.Contains(MissingMetadataDTO.Category);
        var tag = missing.Contains(MissingMetadataDTO.Tag);
        var author = missing.Contains(MissingMetadataDTO.Author);
        var description = missing.Contains(MissingMetadataDTO.Description);
        var cover = missing.Contains(MissingMetadataDTO.Cover);
        var releaseDate = missing.Contains(MissingMetadataDTO.ReleaseDate);
        var pageNumber = missing.Contains(MissingMetadataDTO.PageNumber);

        return query.Where(x =>
            (category && !x.BookModel!.Categories.Any()) ||
            (tag && !x.BookModel!.Tags.Any()) ||
            (author && !x.BookModel!.Authors.Any()) ||
            (description && x.Description.Trim() == string.Empty) ||
            (cover && x.BookModel!.Cover == null) ||
            (releaseDate && x.BookModel!.ReleaseDate == null) ||
            (pageNumber && x.BookModel!.PageNumber == null));
    }

    /// <summary>
    /// Filter books by the exact names of their metadata.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="metadata">The metadata.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<BookSearchView> FilterByMetadata(this IQueryable<BookSearchView> query, BookMetadataFilterDTO? metadata)
    {
        if (metadata?.Author is not null)
        {
            var author = EscapeLike(metadata.Author);
            query = query.Where(x => x.BookModel!.Authors.Any(a => EF.Functions.ILike((a.Author.FirstName + " " + a.Author.LastName).Trim(), author, @"\")));
        }

        if (metadata?.Category is not null)
        {
            var category = EscapeLike(metadata.Category);
            query = query.Where(x => x.BookModel!.Categories.Any(c => EF.Functions.ILike(c.Category.Name, category, @"\")));
        }

        if (metadata?.Tag is not null)
        {
            var tag = EscapeLike(metadata.Tag);
            query = query.Where(x => x.BookModel!.Tags.Any(t => EF.Functions.ILike(t.Tag.Name, tag, @"\")));
        }

        return query;
    }

    /// <summary>
    /// Filter by series name query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The series name.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<SeriesModel> FilterBySeriesNameQuery(this IQueryable<SeriesModel> query, string? name = null)
    {
        if (name is null)
        {
            return query;
        }

        return query.Where(x =>

                // full-text search
                EF.Functions.ToTsVector("english", x.Name).Matches(EF.Functions.PlainToTsQuery("english", name)) ||

                // partial matches
                EF.Functions.ILike(x.Name, $"%{name}%") ||

                // trigram fuzzy match
                PgTrgmExtensions.Similarity(x.Name, name) > 0.2);
    }

    /// <summary>
    /// Sort by series name query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The series name.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<SeriesModel> SortBySeriesNameQuery(this IQueryable<SeriesModel> query, string? name = null)
    {
        if (name is null)
        {
            return query;
        }

        return query.OrderByDescending(x =>

                // full-text search
                (EF.Functions.ToTsVector("english", x.Name).Rank(EF.Functions.PlainToTsQuery("english", name)) * 1.0f) +

                // partial matches
                // soft boost for substring matches
                (EF.Functions.ILike(x.Name, $"%{name}%") ? 0.1f : 0.0f) +

                // trigram fuzzy match
                ((float)PgTrgmExtensions.Similarity(x.Name, name) * 0.3f));
    }

    /// <summary>
    /// Filter by author query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="author">The author.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<AuthorModel> FilterByAuthorQuery(this IQueryable<AuthorModel> query, string? author)
    {
        if (author is null)
        {
            return query;
        }

        return query.Where(x =>

                // full-text search
                EF.Functions.ToTsVector("english", x.FirstName + " " + x.LastName).Matches(EF.Functions.PlainToTsQuery("english", author)) ||

                // partial matches
                EF.Functions.ILike(x.FirstName + " " + x.LastName, $"%{author}%") ||

                // trigram fuzzy match
                PgTrgmExtensions.Similarity(x.FirstName + " " + x.LastName, author) > 0.2);
    }

    /// <summary>
    /// Sort by author query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="author">The author.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<AuthorModel> SortByAuthorQuery(this IQueryable<AuthorModel> query, string? author)
    {
        if (author is null)
        {
            return query;
        }

        return query.OrderByDescending(x =>

                // full-text search
                (EF.Functions.ToTsVector("english", x.FirstName + " " + x.LastName).Rank(EF.Functions.PlainToTsQuery("english", author)) * 1.0f) +

                // partial matches
                // soft boost for substring matches
                (EF.Functions.ILike(x.FirstName + " " + x.LastName, $"%{author}%") ? 0.1f : 0.0f) +

                // trigram fuzzy match
                ((float)PgTrgmExtensions.Similarity(x.FirstName + " " + x.LastName, author) * 0.3f));
    }

    /// <summary>
    /// Filter by category query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The category name.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<CategoryModel> FilterByCategoryQuery(this IQueryable<CategoryModel> query, string? name)
    {
        if (name is null)
        {
            return query;
        }

        return query.Where(x =>

                // full-text search
                EF.Functions.ToTsVector("english", x.Name).Matches(EF.Functions.PlainToTsQuery("english", name)) ||

                // partial matches
                EF.Functions.ILike(x.Name, $"%{name}%") ||

                // trigram fuzzy match
                PgTrgmExtensions.Similarity(x.Name, name) > 0.2);
    }

    /// <summary>
    /// Sort by category query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The category name.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<CategoryModel> SortByCategoryQuery(this IQueryable<CategoryModel> query, string? name)
    {
        if (name is null)
        {
            return query;
        }

        return query.OrderByDescending(x =>

                // full-text search
                (EF.Functions.ToTsVector("english", x.Name).Rank(EF.Functions.PlainToTsQuery("english", name)) * 1.0f) +

                // partial matches
                // soft boost for substring matches
                (EF.Functions.ILike(x.Name, $"%{name}%") ? 0.1f : 0.0f) +

                // trigram fuzzy match
                ((float)PgTrgmExtensions.Similarity(x.Name, name) * 0.3f));
    }

    /// <summary>
    /// Filter by tag query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The tag name.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TagModel> FilterByTagQuery(this IQueryable<TagModel> query, string? name)
    {
        if (name is null)
        {
            return query;
        }

        return query.Where(x =>

                // full-text search
                EF.Functions.ToTsVector("english", x.Name).Matches(EF.Functions.PlainToTsQuery("english", name)) ||

                // partial matches
                EF.Functions.ILike(x.Name, $"%{name}%") ||

                // trigram fuzzy match
                PgTrgmExtensions.Similarity(x.Name, name) > 0.2);
    }

    /// <summary>
    /// Sort by tag query.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The tag name.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<TagModel> SortByTagQuery(this IQueryable<TagModel> query, string? name)
    {
        if (name is null)
        {
            return query;
        }

        return query.OrderByDescending(x =>

                // full-text search
                (EF.Functions.ToTsVector("english", x.Name).Rank(EF.Functions.PlainToTsQuery("english", name)) * 1.0f) +

                // partial matches
                // soft boost for substring matches
                (EF.Functions.ILike(x.Name, $"%{name}%") ? 0.1f : 0.0f) +

                // trigram fuzzy match
                ((float)PgTrgmExtensions.Similarity(x.Name, name) * 0.3f));
    }

    /// <summary>
    /// Only keep series with this name, ignoring the case. The exact match is first.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The name.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<SeriesModel> FilterByExactName(this IQueryable<SeriesModel> query, string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var pattern = EscapeLike(name);
        return query
            .Where(x => EF.Functions.ILike(x.Name, pattern, @"\"))
            .OrderByDescending(x => x.Name == name);
    }

    /// <summary>
    /// Only keep authors with this full name, ignoring the case. The exact match is first.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The name.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<AuthorModel> FilterByExactName(this IQueryable<AuthorModel> query, string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var pattern = EscapeLike(name);
        return query
            .Where(x => EF.Functions.ILike((x.FirstName + " " + x.LastName).Trim(), pattern, @"\"))
            .OrderByDescending(x => (x.FirstName + " " + x.LastName).Trim() == name);
    }

    /// <summary>
    /// Only keep categories with this name, ignoring the case. The exact match is first.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The name.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<CategoryModel> FilterByExactName(this IQueryable<CategoryModel> query, string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var pattern = EscapeLike(name);
        return query
            .Where(x => EF.Functions.ILike(x.Name, pattern, @"\"))
            .OrderByDescending(x => x.Name == name);
    }

    /// <summary>
    /// Only keep tags with this name, ignoring the case. The exact match is first.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="name">The name.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TagModel> FilterByExactName(this IQueryable<TagModel> query, string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var pattern = EscapeLike(name);
        return query
            .Where(x => EF.Functions.ILike(x.Name, pattern, @"\"))
            .OrderByDescending(x => x.Name == name);
    }

    private static string EscapeLike(string value) => value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
