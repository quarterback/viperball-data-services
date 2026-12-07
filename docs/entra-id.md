# Microsoft Entra ID setup

Local development works without a tenant. Enable Entra before exposing mutation endpoints to other users.

## 1. Register the application

In the Microsoft Entra admin center:

1. Create an app registration named `Viperball Data Services`.
2. Select the supported account type appropriate for your tenant.
3. Add a Web redirect URI: `https://localhost:PORT/signin-oidc`.
4. Add the production HTTPS equivalent when deployed.
5. Record the tenant ID and application, or client, ID.

## 2. Add application roles

Edit the app registration manifest and replace its `appRoles` array with `fabric/entra-app-roles.json`. The IDs in that file are stable sample GUIDs for this application. If you generate different IDs, keep the role values exactly:

- `Records.Admin`
- `Records.Certifier`

Assign users or groups through Enterprise applications, then Users and groups. Role assignment is separate from granting sign-in access.

## 3. Configure the application

Use user secrets locally:

```bash
dotnet user-secrets set "AzureAd:Enabled" "true" --project src/Viperball.DataServices
dotnet user-secrets set "AzureAd:TenantId" "YOUR_TENANT_ID" --project src/Viperball.DataServices
dotnet user-secrets set "AzureAd:ClientId" "YOUR_CLIENT_ID" --project src/Viperball.DataServices
dotnet user-secrets set "AzureAd:ClientCredentials:0:SourceType" "ClientSecret" --project src/Viperball.DataServices
dotnet user-secrets set "AzureAd:ClientCredentials:0:ClientSecret" "YOUR_LOCAL_CLIENT_SECRET" --project src/Viperball.DataServices
```

Use the credential form supported by the installed `Microsoft.Identity.Web` version and your environment. Prefer workload identity, managed identity, or certificates in deployed environments over long-lived client secrets. Never commit credentials.

## 4. Verify authorization

- An authenticated user without `Records.Admin` cannot ingest or close findings.
- Only `Records.Certifier` can certify.
- Application services enforce roles even if a route is called directly.
- The UI and mutation endpoints require authentication when Entra is enabled.
- Public read endpoints remain readable in the current implementation. Add authorization requirements to the entire `/api` group if your deployment requires private research data.

## Explain the flow

The browser signs in through OpenID Connect. Entra returns identity and role claims. `Microsoft.Identity.Web` validates the sign-in and establishes the application identity. `OperatorContext` reads the role claims. `Operator.Require` checks the permission before a mutation. Audit records then store the operator name and action.
