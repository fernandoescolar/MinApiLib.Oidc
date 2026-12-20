// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

/// <summary>JSON text in the model, a document in the database, so its fields can be queried there.</summary>
internal sealed class JsonTextSerializer : SerializerBase<string>
{
    private static readonly JsonWriterSettings Relaxed = new() { OutputMode = JsonOutputMode.RelaxedExtendedJson };

    public override string Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
        => BsonDocumentSerializer.Instance.Deserialize(context).ToJson(Relaxed);

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, string value)
        => BsonDocumentSerializer.Instance.Serialize(context, BsonDocument.Parse(value));
}
