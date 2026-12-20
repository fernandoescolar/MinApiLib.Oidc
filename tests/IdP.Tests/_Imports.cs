// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Net;
global using System.Net.Http.Json;
global using System.Reflection;
global using System.Reflection.Emit;
global using System.Text.Json;
global using System.Text.RegularExpressions;

global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Mvc.Testing;
global using Microsoft.Extensions.Caching.Distributed;
global using Microsoft.Extensions.Caching.StackExchangeRedis;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;

global using MinApiLib.Oidc.Redis;
global using MinApiLib.Oidc.Server.Core.DPoP;
global using MinApiLib.Oidc.Server.Core.Models;
global using MinApiLib.Oidc.Server.Core.Stores;
global using MinApiLib.Oidc.Identity;

global using DotNet.Testcontainers.Containers;

global using Testcontainers.MongoDb;
global using Testcontainers.PostgreSql;

global using System.Net.Http.Headers;
global using System.Security.Cryptography;
global using System.Text;
global using IdP.Data;
global using IdP.Startup;
global using IdP.Identity;
global using System.Collections.Concurrent;
global using Microsoft.Extensions.Logging;
global using IdP.Data.EntityFramework;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.AspNetCore.Http.Metadata;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;
global using MinApiLib.Testing.Architecture;
global using System.Security.Cryptography.X509Certificates;
global using DotNet.Testcontainers.Builders;
global using MinApiLib.Ldap;
global using MinApiLib.Ldap.Testing;
global using IdP.Directories;
global using IdP.Ldap;
global using MinApiLib.Ldap.Server;
global using System.Text.Json.Nodes;
global using System.Xml;
global using MinApiLib.Saml;
global using SamlApp = IdP.Tests.Features.Saml.SamlApp;
global using MinApiLib.Saml.Security;
global using DotNet.Testcontainers.Networks;
global using MinApiLib.Oidc.Server.Core.ClientAuthentication;
global using CryptoHelper = MinApiLib.Oidc.Server.Core.Keys.CryptoHelper;
