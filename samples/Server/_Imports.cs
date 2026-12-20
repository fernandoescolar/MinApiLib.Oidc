// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Buffers.Text;
global using System.Net;
global using System.Security.Claims;

global using Microsoft.AspNetCore.Antiforgery;
global using Microsoft.AspNetCore.Authentication;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.AspNetCore.Mvc;

global using MinApiLib.Endpoints;
global using MinApiLib.Oidc.Server.Core.ClientAuthentication;
global using MinApiLib.Oidc.Server.Core.Models;
global using MinApiLib.Oidc.Server.Core.Users;
global using MinApiLib.Oidc.Server.Core.Interaction;
global using MinApiLib.Oidc.Server.MongoDB;

global using Samples;
global using Samples.Server.Passkeys;
global using Samples.Server.Users;

global using System.Collections.Concurrent;
global using System.Security.Cryptography;
global using System.Text.Json;
global using Microsoft.AspNetCore.DataProtection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Samples.Server;
global using Secret = MinApiLib.Oidc.Server.Core.ClientAuthentication.Secret;
