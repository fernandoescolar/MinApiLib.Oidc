# syntax=docker/dockerfile:1
# Builds the identity provider. The context is the repository root, because the project references the libraries in
# src/:
#
#   docker build -f apps/IdP/Dockerfile -t minapilib-oidc-idp .
#
# The frontend is built with Node.js, the backend with the .NET SDK, and the image runs on the ASP.NET Core runtime.

FROM node:24-alpine AS frontend
WORKDIR /app/ClientApp
COPY apps/IdP/ClientApp/package.json apps/IdP/ClientApp/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY apps/IdP/ClientApp/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
# The version of the build. MinVer reads it from the git tags, which the image build has not: the workflow passes the tag.
ARG MINVERVERSIONOVERRIDE=0.0.0-alpha.0.local
WORKDIR /repo
COPY global.json Directory.Build.props Directory.Packages.props dotnet.config .editorconfig ./
COPY samples/ClientApp.targets samples/
COPY src/MinApiLib.Ldap/MinApiLib.Ldap.csproj src/MinApiLib.Ldap/
COPY src/MinApiLib.Ldap.Server/MinApiLib.Ldap.Server.csproj src/MinApiLib.Ldap.Server/
COPY src/MinApiLib.Oidc.Authentication/MinApiLib.Oidc.Authentication.csproj src/MinApiLib.Oidc.Authentication/
COPY src/MinApiLib.Oidc.DPoP/MinApiLib.Oidc.DPoP.csproj src/MinApiLib.Oidc.DPoP/
COPY src/MinApiLib.Oidc.Http/MinApiLib.Oidc.Http.csproj src/MinApiLib.Oidc.Http/
COPY src/MinApiLib.Oidc.Server/MinApiLib.Oidc.Server.csproj src/MinApiLib.Oidc.Server/
COPY src/MinApiLib.Oidc.Server.EntityFramework/MinApiLib.Oidc.Server.EntityFramework.csproj src/MinApiLib.Oidc.Server.EntityFramework/
COPY src/MinApiLib.Oidc.Server.MongoDB/MinApiLib.Oidc.Server.MongoDB.csproj src/MinApiLib.Oidc.Server.MongoDB/
COPY src/MinApiLib.Oidc.Identity/MinApiLib.Oidc.Identity.csproj src/MinApiLib.Oidc.Identity/
COPY src/MinApiLib.Oidc.Identity.EntityFramework/MinApiLib.Oidc.Identity.EntityFramework.csproj src/MinApiLib.Oidc.Identity.EntityFramework/
COPY src/MinApiLib.Oidc.Identity.MongoDB/MinApiLib.Oidc.Identity.MongoDB.csproj src/MinApiLib.Oidc.Identity.MongoDB/
COPY src/MinApiLib.Oidc.Redis/MinApiLib.Oidc.Redis.csproj src/MinApiLib.Oidc.Redis/
COPY src/MinApiLib.Saml/MinApiLib.Saml.csproj src/MinApiLib.Saml/
COPY src/MinApiLib.Scim/MinApiLib.Scim.csproj src/MinApiLib.Scim/
COPY src/MinApiLib.Scim.EntityFramework/MinApiLib.Scim.EntityFramework.csproj src/MinApiLib.Scim.EntityFramework/
COPY src/MinApiLib.Scim.MongoDB/MinApiLib.Scim.MongoDB.csproj src/MinApiLib.Scim.MongoDB/
COPY apps/Directory.Build.props apps/
COPY apps/IdP.Data/IdP.Data.csproj apps/IdP.Data/
COPY apps/IdP.Data.EntityFramework/IdP.Data.EntityFramework.csproj apps/IdP.Data.EntityFramework/
COPY apps/IdP.Data.MongoDB/IdP.Data.MongoDB.csproj apps/IdP.Data.MongoDB/
COPY apps/IdP/IdP.csproj apps/IdP/
RUN dotnet restore apps/IdP/IdP.csproj
COPY src/ src/
COPY apps/ apps/
COPY --from=frontend /app/wwwroot apps/IdP/wwwroot
# The frontend is already built (SkipClientApp). A framework-dependent, portable publish runs on any architecture.
RUN dotnet publish apps/IdP/IdP.csproj -c Release --no-restore -o /out -p:SkipClientApp=true -p:UseAppHost=false
RUN mkdir /data

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /out ./
# The SQLite database, used when no other is configured. Mount a volume here to keep it.
COPY --from=build --chown=$APP_UID:$APP_UID /data /data
VOLUME /data
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0 \
    ConnectionStrings__Sqlite="Data Source=/data/idp.db"
# Health: GET /health answers 200 when the database is reachable.
EXPOSE 8080
# The LDAP server, when it is enabled.
EXPOSE 389 636
USER $APP_UID
ENTRYPOINT ["dotnet", "IdP.dll"]
