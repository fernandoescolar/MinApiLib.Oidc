// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

public static class Paging
{
    public static int Size(int? pageSize) => Math.Clamp(pageSize ?? 25, 1, 200);

    public static int Number(int? page) => Math.Max(page ?? 1, 1);

    public static int Skip(int? page, int? pageSize) => (Number(page) - 1) * Size(pageSize);
}
