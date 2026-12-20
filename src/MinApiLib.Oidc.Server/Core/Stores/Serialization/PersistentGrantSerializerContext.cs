// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Stores.Serialization;

/// <summary>
/// Source-generated serialization metadata for the built-in persisted grant types. It produces the same JSON as the
/// reflection-based serializer it replaces; grant types it does not know fall back to reflection.
/// </summary>
[JsonSourceGenerationOptions(
    IgnoreReadOnlyProperties = true,
    Converters = [typeof(ClaimConverter), typeof(ClaimsPrincipalConverter)])]
[JsonSerializable(typeof(AuthorizationCode))]
[JsonSerializable(typeof(RefreshToken))]
[JsonSerializable(typeof(Token))]
[JsonSerializable(typeof(Consent))]
[JsonSerializable(typeof(DeviceCode))]
[JsonSerializable(typeof(AuthorizationNonce))]
[JsonSerializable(typeof(PushedAuthorizationRequest))]
internal sealed partial class PersistentGrantSerializerContext : JsonSerializerContext
{
}
