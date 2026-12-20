// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>The identifiers of SAML 2.0.</summary>
public static class SamlConstants
{
    /// <summary>The namespaces of the XML.</summary>
    public static class Namespaces
    {
        /// <summary>Assertions (<c>saml</c>).</summary>
        public const string Assertion = "urn:oasis:names:tc:SAML:2.0:assertion";

        /// <summary>Messages (<c>samlp</c>).</summary>
        public const string Protocol = "urn:oasis:names:tc:SAML:2.0:protocol";

        /// <summary>Metadata (<c>md</c>).</summary>
        public const string Metadata = "urn:oasis:names:tc:SAML:2.0:metadata";

        /// <summary>XML signatures (<c>ds</c>).</summary>
        public const string Signature = "http://www.w3.org/2000/09/xmldsig#";

        /// <summary>XML encryption (<c>xenc</c>).</summary>
        public const string Encryption = "http://www.w3.org/2001/04/xmlenc#";
    }

    /// <summary>How a message travels.</summary>
    public static class Bindings
    {
        /// <summary>In the query of a redirect.</summary>
        public const string Redirect = "urn:oasis:names:tc:SAML:2.0:bindings:HTTP-Redirect";

        /// <summary>In a form that the browser posts.</summary>
        public const string Post = "urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST";
    }

    /// <summary>The formats of the identifier of the user.</summary>
    public static class NameIdFormats
    {
        /// <summary>Any.</summary>
        public const string Unspecified = "urn:oasis:names:tc:SAML:1.1:nameid-format:unspecified";

        /// <summary>An e-mail address.</summary>
        public const string EmailAddress = "urn:oasis:names:tc:SAML:1.1:nameid-format:emailAddress";

        /// <summary>An opaque identifier, always the same for that user and application.</summary>
        public const string Persistent = "urn:oasis:names:tc:SAML:2.0:nameid-format:persistent";

        /// <summary>An opaque identifier for one session.</summary>
        public const string Transient = "urn:oasis:names:tc:SAML:2.0:nameid-format:transient";
    }

    /// <summary>The formats of the names of the attributes.</summary>
    public static class AttributeNameFormats
    {
        /// <summary>Any.</summary>
        public const string Unspecified = "urn:oasis:names:tc:SAML:2.0:attrname-format:unspecified";

        /// <summary>A simple name.</summary>
        public const string Basic = "urn:oasis:names:tc:SAML:2.0:attrname-format:basic";

        /// <summary>A URI.</summary>
        public const string Uri = "urn:oasis:names:tc:SAML:2.0:attrname-format:uri";
    }

    /// <summary>How the user signed in.</summary>
    public static class AuthenticationContexts
    {
        /// <summary>It is not said.</summary>
        public const string Unspecified = "urn:oasis:names:tc:SAML:2.0:ac:classes:unspecified";

        /// <summary>With a password.</summary>
        public const string Password = "urn:oasis:names:tc:SAML:2.0:ac:classes:Password";

        /// <summary>With a password over TLS.</summary>
        public const string PasswordProtectedTransport = "urn:oasis:names:tc:SAML:2.0:ac:classes:PasswordProtectedTransport";

        /// <summary>With more than one factor (the profile of REFEDS).</summary>
        public const string RefedsMfa = "https://refeds.org/profile/mfa";

        /// <summary>With more than one factor (the name Microsoft uses).</summary>
        public const string MicrosoftMfa = "http://schemas.microsoft.com/claims/multipleauthn";
    }

    /// <summary>The results of a request.</summary>
    public static class StatusCodes
    {
        /// <summary>It went well.</summary>
        public const string Success = "urn:oasis:names:tc:SAML:2.0:status:Success";

        /// <summary>The request is wrong.</summary>
        public const string Requester = "urn:oasis:names:tc:SAML:2.0:status:Requester";

        /// <summary>The server of the answer failed.</summary>
        public const string Responder = "urn:oasis:names:tc:SAML:2.0:status:Responder";

        /// <summary>The user could not sign in (second level).</summary>
        public const string AuthnFailed = "urn:oasis:names:tc:SAML:2.0:status:AuthnFailed";

        /// <summary>The request was passive, and the user has to sign in (second level).</summary>
        public const string NoPassive = "urn:oasis:names:tc:SAML:2.0:status:NoPassive";

        /// <summary>The user cannot sign in in the way that was asked (second level).</summary>
        public const string NoAuthnContext = "urn:oasis:names:tc:SAML:2.0:status:NoAuthnContext";

        /// <summary>The identifier cannot have the format that was asked (second level).</summary>
        public const string InvalidNameIdPolicy = "urn:oasis:names:tc:SAML:2.0:status:InvalidNameIDPolicy";

        /// <summary>The user is not known (second level).</summary>
        public const string UnknownPrincipal = "urn:oasis:names:tc:SAML:2.0:status:UnknownPrincipal";

        /// <summary>Not every application of the session closed it (second level).</summary>
        public const string PartialLogout = "urn:oasis:names:tc:SAML:2.0:status:PartialLogout";
    }
}
