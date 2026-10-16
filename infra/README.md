# SupplyGuard infrastructure

This subscription-scope Bicep creates the approved Sweden Central topology: B1 Linux App Service, FC1 .NET isolated Functions, private SQL S0, three restricted storage accounts, EU Data Zone OpenAI deployments, Key Vault RBAC, Log Analytics/Application Insights, and a VNet with delegated compute and private-endpoint subnets. Private endpoints add DNS zones for SQL and `privatelink.openai.azure.com`; budget for their hourly and private-link data-processing charges in addition to the prepare-plan baseline.

Before deployment, register the web OIDC app and API/function audiences in Entra. Supply the required `appClientSecret`, `appClientId`, `apiAudience`, and `functionAudience` parameters at deployment; they are intentionally omitted from `main.parameters.json`. The client secret is secure input only and is seeded into Key Vault. The known tenant, deployer, approved-user, and SQL administrator values are populated in the example parameters.

After deployment, set `Workflow__ApiIdentityObjectId` and `Workflow__FunctionIdentityObjectId` to the corresponding managed identity object IDs. From a private-connected SQL operator workstation, run `infra/sql/bootstrap-supplyguard.sql` after Bicep completes and before publishing/enabling Live code. The script creates contained Entra users and grants initial schema permissions; replace the example principal names with the actual managed-identity display names. The SQL server is Entra-only and public access is disabled.

The App Service/Functions code ZIPs and frontend publish output are deployment prerequisites. This scaffold does not deploy code, create Entra registrations, run SQL migrations, or create Azure resources.
