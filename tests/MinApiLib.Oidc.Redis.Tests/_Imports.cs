// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.Extensions.Caching.Distributed;
global using Microsoft.Extensions.Caching.StackExchangeRedis;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;

global using MinApiLib.Oidc.DPoP;
global using MinApiLib.Oidc.Redis;
global using MinApiLib.Oidc.Server.Core.DPoP;

global using StackExchange.Redis;

global using Testcontainers.Redis;
