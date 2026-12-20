// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.Groups;

// The endpoints of /Groups: the resource endpoints, served by the IScimGroupProvider.
internal sealed record GetGroup() : Resources.GetResource.Handler<IScimGroupProvider>(ScimResource.Group);
internal sealed record ListGroups() : Resources.ListResources.Handler<IScimGroupProvider>(ScimResource.Group);
internal sealed record SearchGroups() : Resources.SearchResources.Handler<IScimGroupProvider>(ScimResource.Group);
internal sealed record CreateGroup() : Resources.CreateResource.Handler<IScimGroupProvider>(ScimResource.Group);
internal sealed record ReplaceGroup() : Resources.ReplaceResource.Handler<IScimGroupProvider>(ScimResource.Group);
internal sealed record PatchGroup() : Resources.PatchResource.Handler<IScimGroupProvider>(ScimResource.Group);
internal sealed record DeleteGroup() : Resources.DeleteResource.Handler<IScimGroupProvider>(ScimResource.Group);
