// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.DeviceFlow;

/// <summary>
/// Default user code service implementation.
/// </summary>
/// <seealso cref="MinApiLib.Oidc.Server.Core.DeviceFlow.IUserCodeService" />
[RegisterInIServiceCollection(typeof(IUserCodeService))]
public class DefaultUserCodeService : IUserCodeService
{
    private readonly IEnumerable<IUserCodeGenerator> _generators;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultUserCodeService"/> class.
    /// </summary>
    /// <param name="generators">The generators.</param>
    /// <exception cref="ArgumentNullException">generators</exception>
    public DefaultUserCodeService(IEnumerable<IUserCodeGenerator> generators)
    {
        _generators = generators ?? throw new ArgumentNullException(nameof(generators));
    }

    /// <summary>
    /// Gets the user code generator.
    /// </summary>
    /// <param name="userCodeType">Type of user code.</param>
    /// <returns></returns>
    public Task<IUserCodeGenerator?> GetGenerator(string userCodeType) =>
        Task.FromResult(_generators.FirstOrDefault(x => x.UserCodeType == userCodeType));
}
