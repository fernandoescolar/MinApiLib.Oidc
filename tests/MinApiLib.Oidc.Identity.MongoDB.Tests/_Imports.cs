// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Security.Claims;
global using System.Security.Cryptography;
global using System.Text;

global using Microsoft.AspNetCore.DataProtection;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;

global using MinApiLib.Oidc.Identity;
global using MinApiLib.Oidc.Identity.MongoDB;

global using MongoDB.Bson;
global using MongoDB.Driver;

global using Testcontainers.MongoDb;
