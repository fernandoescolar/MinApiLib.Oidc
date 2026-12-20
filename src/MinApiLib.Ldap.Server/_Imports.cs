// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

global using System.Buffers;
global using System.Collections.Concurrent;
global using System.IO.Pipelines;
global using System.Net;
global using System.Net.Security;
global using System.Net.Sockets;
global using System.Runtime.CompilerServices;
global using System.Security.Authentication;
global using System.Security.Cryptography;
global using System.Text;

global using Microsoft.AspNetCore.Connections;
global using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;

global using MinApiLib.Ldap.Protocol;
global using MinApiLib.Ldap.Server;
