// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>How a message travels through the browser.</summary>
public enum SamlBinding
{
    /// <summary>In the query of a redirect.</summary>
    Redirect,

    /// <summary>In a form that the page posts.</summary>
    Post
}
