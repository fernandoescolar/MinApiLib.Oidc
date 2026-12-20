// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Users;

// The endpoints of /Users: the resource endpoints, served by the IScimUserProvider.
internal sealed record GetUser() : Resources.GetResource.Handler<IScimUserProvider>(ScimResource.User);
internal sealed record ListUsers() : Resources.ListResources.Handler<IScimUserProvider>(ScimResource.User);
internal sealed record SearchUsers() : Resources.SearchResources.Handler<IScimUserProvider>(ScimResource.User);
internal sealed record CreateUser() : Resources.CreateResource.Handler<IScimUserProvider>(ScimResource.User);
internal sealed record ReplaceUser() : Resources.ReplaceResource.Handler<IScimUserProvider>(ScimResource.User);
internal sealed record PatchUser() : Resources.PatchResource.Handler<IScimUserProvider>(ScimResource.User);
internal sealed record DeleteUser() : Resources.DeleteResource.Handler<IScimUserProvider>(ScimResource.User);
