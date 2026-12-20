// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Installations;

/// <summary>
/// The Docker image under test: built from this repository, or the one in the environment variable <c>IDP_IMAGE</c>,
/// to check an image that is already published.
/// </summary>
public static class IdPImage
{
    public static async Task<string> GetAsync()
    {
        if (Environment.GetEnvironmentVariable("IDP_IMAGE") is { Length: > 0 } published)
        {
            return published;
        }

        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "MinApiLib.Oidc.slnx")))
        {
            root = root.Parent ?? throw new InvalidOperationException("The tests do not run from the repository: set IDP_IMAGE.");
        }

        // With BuildKit, which caches the restored packages between runs. The image stays, so the next build is fast.
        var image = new BuildKitImageFromDockerfileBuilder("docker:29-cli")
            .WithContextDirectory(root.FullName)
            .WithDockerfileDirectory(root.FullName)
            .WithDockerfile("apps/IdP/Dockerfile")
            .WithName("localhost/minapilib-oidc-idp:integration-tests")
            .WithCleanUp(false)
            .WithDeleteIfExists(false)
            .Build();
        await image.CreateAsync();
        return image.FullName;
    }
}
