// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Linq.Expressions;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Xml.Linq;

global using Microsoft.AspNetCore.DataProtection.Repositories;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.Data.Sqlite;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.EntityFrameworkCore.ChangeTracking;
global using Microsoft.EntityFrameworkCore.Design;
global using Microsoft.EntityFrameworkCore.Diagnostics;
global using Microsoft.EntityFrameworkCore.Metadata.Builders;
global using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
global using Microsoft.EntityFrameworkCore.Storage;
global using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;

global using Npgsql;

global using MinApiLib.Oidc.Identity.EntityFramework;
global using MinApiLib.Oidc.Server.Core.Models;
global using MinApiLib.Oidc.Server.EntityFramework;
global using MinApiLib.Scim.Abstractions;
global using MinApiLib.Scim.EntityFramework;
global using MinApiLib.Scim.Protocol;
