// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Globalization;
global using System.Linq.Expressions;
global using System.Text.Json.Nodes;
global using System.Text.RegularExpressions;
global using System.Xml.Linq;

global using Microsoft.AspNetCore.DataProtection.Repositories;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.Extensions.DependencyInjection;

global using MongoDB.Bson;
global using MongoDB.Bson.IO;
global using MongoDB.Bson.Serialization;
global using MongoDB.Bson.Serialization.IdGenerators;
global using MongoDB.Bson.Serialization.Serializers;
global using MongoDB.Driver;
global using MongoDB.Driver.Linq;

global using MinApiLib.Oidc.Identity.MongoDB;
global using MinApiLib.Oidc.Server.Core.Models;
global using MinApiLib.Oidc.Server.MongoDB;
global using MinApiLib.Scim.Abstractions;
global using MinApiLib.Scim.MongoDB;
global using MinApiLib.Scim.Protocol;
