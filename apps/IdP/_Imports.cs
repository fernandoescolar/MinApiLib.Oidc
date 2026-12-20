// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Buffers.Text;
global using System.Net;
global using System.Net.Security;
global using System.Linq.Expressions;
global using System.Runtime.CompilerServices;
global using System.Security.Claims;
global using System.Text.Json;
global using System.Text.Json.Serialization;

global using Microsoft.AspNetCore.Antiforgery;
global using Microsoft.AspNetCore.Authentication;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using FluentValidation;

global using MinApiLib.Endpoints;
global using MinApiLib.FluentValidation;
global using MinApiLib.OperationCanceled;
global using MinApiLib.Oidc.Server;
global using MinApiLib.Oidc.Server.Core.ClientAuthentication;
global using MinApiLib.Oidc.Server.Core.Events;
global using MinApiLib.Oidc.Server.Core.IdentityModel;
global using MinApiLib.Oidc.Server.Core.Models;
global using MinApiLib.Oidc.Server.Core.Stores;
global using MinApiLib.Oidc.Server.Core.Users;
global using MinApiLib.Oidc.Identity;

global using IdP.Auditing;
global using IdP.Infrastructure;
global using IdP.Infrastructure.Email;
global using IdP.Data;
global using IdP.Data.EntityFramework;
global using IdP.Data.MongoDB;
global using IdP.Identity;
global using IdP.Directories;
global using MinApiLib.Ldap;
global using MinApiLib.Ldap.Server;
global using MinApiLib.Oidc.Server.Core.Infrastructure;
global using MinApiLib.Oidc.Server.Features.DeviceFlow;
global using MinApiLib.Oidc.Server.Features.Session;
global using MinApiLib.Oidc.Server.Features.Tokens;
global using IdP.Features;

global using System.Globalization;
global using System.Net.Mail;
global using System.Reflection;
global using System.Security.Cryptography;
global using System.Security.Cryptography.X509Certificates;
global using System.Text;
global using System.Text.Encodings.Web;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization.Metadata;
global using System.Threading.Channels;
global using System.Threading.RateLimiting;
global using IdP;
global using IdP.Ldap;
global using IdP.Scim;
global using IdP.Startup;
global using Microsoft.Data.Sqlite;
global using Microsoft.AspNetCore.Authentication.Cookies;
global using Microsoft.AspNetCore.Authentication.OpenIdConnect;
global using Microsoft.AspNetCore.DataProtection;
global using Microsoft.AspNetCore.DataProtection.KeyManagement;
global using Microsoft.AspNetCore.DataProtection.Repositories;
global using Microsoft.AspNetCore.HttpOverrides;
global using Microsoft.AspNetCore.RateLimiting;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Diagnostics.HealthChecks;
global using Microsoft.IdentityModel.Protocols.OpenIdConnect;
global using MinApiLib.Oidc.Server.Core.Clients;
global using MinApiLib.Oidc.Server.Core.Keys;
global using MinApiLib.Oidc.Server.Core.DeviceFlow;
global using MinApiLib.Oidc.Server.Core.DPoP;
global using MinApiLib.Oidc.Server.Core.Interaction;
global using MinApiLib.Oidc.Server.Core.Sessions;
global using MinApiLib.Scim;
global using MinApiLib.Scim.Abstractions;
global using MinApiLib.Scim.Protocol;
global using Secret = MinApiLib.Oidc.Server.Core.ClientAuthentication.Secret;
global using SecurityAlgorithms = Microsoft.IdentityModel.Tokens.SecurityAlgorithms;
