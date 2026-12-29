// <copyright file="Mapper.AccessTokens.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.AccessToken;
using KapitelShelf.Data.Models.AccessTokens;
using Riok.Mapperly.Abstractions;

namespace KapitelShelf.Api.Mappings;

/// <summary>
/// The access tokens mapper.
/// </summary>
public sealed partial class Mapper
{
    /// <summary>
    /// Map an access token model to an access token dto.
    /// </summary>
    /// <param name="model">The access token model.</param>
    /// <returns>The access token dto.</returns>
    [MapperIgnoreSource(nameof(AccessTokenModel.TokenHash))]
    [MapperIgnoreSource(nameof(AccessTokenModel.AccountId))]
    [MapperIgnoreSource(nameof(AccessTokenModel.Account))]
    [MapperIgnoreSource(nameof(AccessTokenModel.UserId))]
    [MapperIgnoreSource(nameof(AccessTokenModel.User))]
    public partial AccessTokenDTO AccessTokenModelToAccessTokenDto(AccessTokenModel model);

    /// <summary>
    /// Map an access token scope dto to an access token scope.
    /// </summary>
    /// <param name="dto">The access token scope dto.</param>
    /// <returns>The access token scope.</returns>
    public partial AccessTokenScope AccessTokenScopeDtoToAccessTokenScope(AccessTokenScopeDTO dto);
}
