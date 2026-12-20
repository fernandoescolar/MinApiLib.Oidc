// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>The schema URNs, the media type and the path of SCIM 2.0 (RFC 7643 and RFC 7644).</summary>
public static class ScimConstants
{
    /// <summary>Where the endpoints are mapped: <c>/scim/v2</c>.</summary>
    public const string Path = "/scim/v2";

    /// <summary><c>application/scim+json</c>, the media type of every response.</summary>
    public const string MediaType = "application/scim+json";

    /// <summary>The resource type and schema URN of users.</summary>
    public const string UserResourceType = "User";

    /// <summary>The resource type and schema URN of groups.</summary>
    public const string GroupResourceType = "Group";

    /// <summary>The endpoint of the users, relative to <see cref="Path"/>.</summary>
    public const string UsersEndpoint = "/Users";

    /// <summary>The endpoint of the groups, relative to <see cref="Path"/>.</summary>
    public const string GroupsEndpoint = "/Groups";

    /// <summary>The schema URNs of RFC 7643 and RFC 7644.</summary>
    public static class Schemas
    {
        public const string User = "urn:ietf:params:scim:schemas:core:2.0:User";
        public const string EnterpriseUser = "urn:ietf:params:scim:schemas:extension:enterprise:2.0:User";
        public const string Group = "urn:ietf:params:scim:schemas:core:2.0:Group";
        public const string ServiceProviderConfig = "urn:ietf:params:scim:schemas:core:2.0:ServiceProviderConfig";
        public const string ResourceType = "urn:ietf:params:scim:schemas:core:2.0:ResourceType";
        public const string Schema = "urn:ietf:params:scim:schemas:core:2.0:Schema";
        public const string ListResponse = "urn:ietf:params:scim:api:messages:2.0:ListResponse";
        public const string PatchOp = "urn:ietf:params:scim:api:messages:2.0:PatchOp";
        public const string SearchRequest = "urn:ietf:params:scim:api:messages:2.0:SearchRequest";
        public const string Error = "urn:ietf:params:scim:api:messages:2.0:Error";
    }
}
