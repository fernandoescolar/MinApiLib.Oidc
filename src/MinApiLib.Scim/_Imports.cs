// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Globalization;
global using System.Security.Claims;
global using System.Text.Json;
global using System.Text.Json.Nodes;

global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;

global using MinApiLib.Endpoints;

global using System.Diagnostics.CodeAnalysis;
global using System.Text;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Extensions.DependencyInjection.Extensions;

global using MinApiLib.Scim.Abstractions;
global using MinApiLib.Scim.Http;
global using MinApiLib.Scim.Protocol;
