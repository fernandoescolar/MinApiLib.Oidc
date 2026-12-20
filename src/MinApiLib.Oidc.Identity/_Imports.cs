// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Globalization;
global using System.Security.Claims;
global using System.Security.Cryptography;
global using System.Text;

global using Microsoft.AspNetCore.Authentication;
global using Microsoft.AspNetCore.Authentication.Cookies;
global using Microsoft.AspNetCore.DataProtection;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Logging;

global using MinApiLib.Oidc.Server;
global using MinApiLib.Oidc.Server.Core.IdentityModel;
global using MinApiLib.Oidc.Server.Core.Models;
global using MinApiLib.Oidc.Server.Core.Users;
global using MinApiLib.Oidc.Server.Core.Validation;
global using MinApiLib.Oidc.Server.Features.Tokens.Grants;

global using MinApiLib.Oidc.Identity;
