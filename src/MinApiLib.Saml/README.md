# MinApiLib.Saml

The SAML 2.0 messages of an identity provider, for .NET. The package reads and checks the requests of the applications
(service providers) and writes the signed answers. It has no endpoints, no pages and no storage: those are of the host.
[The identity provider of this repository](../../apps/IdP/README.md#saml-applications) is built on it. It targets
`net10.0` and `net11.0`.

| What | Types |
|---|---|
| Requests to sign in | `SamlMessage`, `SamlAuthnRequest` |
| Answers with an assertion | `SamlResponse`, `SamlAssertion`, `SamlClaim`, `SamlResponseOptions` |
| Single logout | `SamlLogoutRequest`, `SamlLogoutResponse` |
| Sending a message | `SamlOutgoingMessage`, with the HTTP-Redirect and HTTP-POST bindings, and `SamlPostPage` |
| Metadata | `SamlServiceProviderMetadata` (read), `SamlIdentityProviderMetadata` (write) |
| Signatures and encryption | `SamlSignature`, `SamlEncryption` |

## Usage

Read the request and check who sends it. What is not valid throws `SamlException`:

```csharp
var message = SamlMessage.FromQuery(http.Request.QueryString.Value);   // or FromForm(...), for the POST binding
var request = SamlAuthnRequest.Read(message);
var application = await FindApplicationAsync(request.Issuer);

if (!message.IsSignedBy(application.Certificates))
{
    throw new SamlException("The signature is not valid.");
}
```

Once the user is signed in, write the answer:

```csharp
var xml = new SamlResponse
{
    Issuer = "https://login.example.com/saml/metadata",
    Destination = application.ConsumerUrl,
    InResponseTo = request.Id,
    IssueInstant = DateTimeOffset.UtcNow,
    Assertion = new()
    {
        Audience = application.EntityId,
        NameId = new(user.Id, SamlConstants.NameIdFormats.Persistent),
        AuthenticatedAt = signedInAt,
        SessionIndex = sessionIndex,
        AuthenticationContext = SamlConstants.AuthenticationContexts.PasswordProtectedTransport,
        Attributes = [new("email", [user.Email])]
    }
}.ToXml(new() { SigningCertificate = certificate });

var page = new SamlOutgoingMessage(xml, application.ConsumerUrl, IsResponse: true, message.RelayState).ToPostPage();
http.Response.Headers.ContentSecurityPolicy = SamlPostPage.ContentSecurityPolicy;
await http.Response.WriteAsync(page.Html);
```

The assertion is always signed. `SignResponse` signs the whole message too, and `EncryptionCertificate` encrypts the
assertion for the application, with AES-256-GCM or AES-256-CBC.

## What the package checks, and what is up to you

The package:

- refuses XML with a document type, so without entities, drops the comments, and refuses messages of more than 1 MiB once
  decompressed;
- accepts one signature, of the message itself: a signed message inside another one (signature wrapping) is refused;
- accepts RSA keys of at least 2048 bits with SHA-256 or longer, and never SHA-1;
- sends messages only to `http` and `https` addresses.

The host has to:

- **answer only to a registered address**, whatever the request says. Otherwise, anybody can ask for the assertion of
  somebody else;
- check the `Destination` and, in a logout, the dates;
- decide what to do with a message that is not signed. `IsSigned` says it;
- send as the identifier only an e-mail address that the user verified.

## Limits

It is the side of the identity provider. There is no artifact binding, SOAP, attribute queries or SAML 1.1, and it does
not read the assertions of other identity providers.
