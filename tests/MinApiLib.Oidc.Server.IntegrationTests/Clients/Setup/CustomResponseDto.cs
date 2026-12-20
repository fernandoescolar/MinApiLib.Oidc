// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.IntegrationTests.Clients.Setup;

public class CustomResponseDto
{
    public string string_value { get; set; }
    public int int_value { get; set; }

    public CustomResponseDto nested { get; set; }

    public static CustomResponseDto Create
    {
        get
        {
            return new CustomResponseDto
            {
                string_value = "dto_string",
                int_value = 43,
                nested = new CustomResponseDto
                {
                    string_value = "dto_nested_string",
                    int_value = 44
                }
            };
        }
    }
}
