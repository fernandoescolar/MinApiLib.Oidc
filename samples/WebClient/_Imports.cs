// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Net;
global using System.Security.Cryptography;
global using System.Text;
global using System.Globalization;
global using System.Text.Json;

global using Microsoft.AspNetCore.Authentication;
global using Microsoft.AspNetCore.Authentication.OpenIdConnect;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using MinApiLib.Endpoints;
global using Samples;
global using MinApiLib.Oidc.DPoP;
global using MinApiLib.Oidc.Authentication;
global using MinApiLib.Oidc.Http;

global using System.Text.Encodings.Web;
global using Samples.WebClient;
