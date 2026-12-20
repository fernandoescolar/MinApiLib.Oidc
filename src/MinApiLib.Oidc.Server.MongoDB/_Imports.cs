// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Collections.Concurrent;
global using System.Reactive.Concurrency;
global using System.Reactive.Linq;
global using System.Reactive.Subjects;

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;

global using MinApiLib.Oidc.Server.Core.Cors;
global using MinApiLib.Oidc.Server.Core.IdentityModel;
global using MinApiLib.Oidc.Server.Core.Keys;
global using MinApiLib.Oidc.Server.Core.Models;
global using MinApiLib.Oidc.Server.Core.Stores;
global using MinApiLib.Oidc.Server.Core.Stores.Serialization;
global using MinApiLib.Oidc.Server.Core.DeviceFlow;
global using MinApiLib.Oidc.Server.Features.DeviceFlow;

global using MongoDB.Bson;
global using MongoDB.Bson.Serialization;
global using MongoDB.Bson.Serialization.Conventions;
global using MongoDB.Driver;

global using MinApiLib.Oidc.Server.MongoDB;
