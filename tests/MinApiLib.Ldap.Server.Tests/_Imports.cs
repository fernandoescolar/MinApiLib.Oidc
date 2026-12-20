// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Net;
global using System.Net.Security;
global using System.Net.Sockets;
global using System.Runtime.CompilerServices;
global using System.Security.Cryptography;
global using System.Security.Cryptography.X509Certificates;
global using System.Text;

global using DotNet.Testcontainers.Builders;
global using DotNet.Testcontainers.Configurations;
global using DotNet.Testcontainers.Containers;

global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;

global using MinApiLib.Ldap;
global using MinApiLib.Ldap.Protocol;
global using MinApiLib.Ldap.Server;
