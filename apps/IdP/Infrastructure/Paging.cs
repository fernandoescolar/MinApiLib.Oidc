// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

public static class Paging
{
    public static int Size(int? pageSize) => Math.Clamp(pageSize ?? 25, 1, 200);

    public static int Number(int? page) => Math.Max(page ?? 1, 1);

    public static int Skip(int? page, int? pageSize) => (Number(page) - 1) * Size(pageSize);

    /// <summary>The documents of page <paramref name="page"/>, of <paramref name="pageSize"/> documents each.</summary>
    public static IFindFluent<TDocument, TDocument> Page<TDocument>(this IFindFluent<TDocument, TDocument> find, int? page, int? pageSize)
        => find.Skip(Skip(page, pageSize)).Limit(Size(pageSize));
}
