// <copyright file="AccessTokensLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Cryptography;
using System.Text;
using KapitelShelf.Api.DTOs.AccessToken;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Data;
using KapitelShelf.Data.Models.AccessTokens;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initializes a new instance of the <see cref="AccessTokensLogic"/> class.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="mapper">The mapper.</param>
public class AccessTokensLogic(IDbContextFactory<KapitelShelfDBContext> dbContextFactory, Mapper mapper) : IAccessTokensLogic
{
    // makes a leaked token recognizable
    private const string TokenPrefix = "kapitelshelf_";

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly Mapper mapper = mapper;

    /// <inheritdoc/>
    public async Task<List<AccessTokenDTO>> GetAccessTokensAsync(Guid accountId, Guid userId)
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.AccessTokens
            .AsNoTracking()
            .Where(x => x.AccountId == accountId && x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => this.mapper.AccessTokenModelToAccessTokenDto(x))
            .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<CreatedAccessTokenDTO?> CreateAccessTokenAsync(Guid accountId, CreateAccessTokenDTO createDto)
    {
        ArgumentNullException.ThrowIfNull(createDto);

        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        if (!await context.Profiles.AnyAsync(x => x.Id == createDto.UserId))
        {
            return null;
        }

        var token = TokenPrefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        context.AccessTokens.Add(new AccessTokenModel
        {
            Name = createDto.Name.Trim(),
            TokenHash = Hash(token),
            Scope = this.mapper.AccessTokenScopeDtoToAccessTokenScope(createDto.Scope),
            AccountId = accountId,
            UserId = createDto.UserId,
        });
        await context.SaveChangesAsync();

        return new CreatedAccessTokenDTO { Token = token };
    }

    /// <inheritdoc/>
    public async Task<bool> RevokeAccessTokenAsync(Guid accountId, Guid accessTokenId)
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.AccessTokens
            .Where(x => x.Id == accessTokenId && x.AccountId == accountId)
            .ExecuteDeleteAsync() > 0;
    }

    /// <inheritdoc/>
    public async Task<AccessTokenModel?> ValidateAsync(string token)
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        // disabled accounts and accounts without a role cannot log in either
        var hash = Hash(token);
        return await context.AccessTokens
            .AsNoTracking()
            .Where(x => x.TokenHash == hash)
            .Where(x => x.Account.LockoutEnd == null || x.Account.LockoutEnd != AccountsLogic.DisabledLockoutEnd)
            .Where(x => context.UserRoles.Any(r => r.UserId == x.AccountId))
            .SingleOrDefaultAsync();
    }

    // the token is long and random, so it does not need a slow password hash
    private static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
