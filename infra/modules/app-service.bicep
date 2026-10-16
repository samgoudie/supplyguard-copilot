param location string
param tags object
param appServiceName string
param appServicePlanId string
param subnetId string
param keyVaultName string
param appInsightsConnectionString string
param sqlServerName string
param lakeName string
param evidenceName string
param functionName string
param foundryName string
param tenantId string
param approvedUserObjectId string
param appClientId string
param apiAudience string
param functionAudience string
param openAiApiVersion string

resource app 'Microsoft.Web/sites@2026-08-01' = {
  name: appServiceName
  location: location
  tags: tags
  kind: 'app,linux'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: appServicePlanId
    httpsOnly: true
    virtualNetworkSubnetId: subnetId
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|8.0'
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      healthCheckPath: '/healthz'
      http20Enabled: true
      alwaysOn: true
      appSettings: [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'ASPNETCORE_URLS', value: 'http://0.0.0.0:8080' }
        { name: 'Workflow__Profile', value: 'Live' }
        {
          name: 'ConnectionStrings__SupplyGuard'
          value: 'Server=tcp:${sqlServerName}.database.windows.net,1433;Database=SupplyGuard;Encrypt=True;TrustServerCertificate=False;Authentication=Active Directory Managed Identity'
        }
        { name: 'Authentication__TenantId', value: tenantId }
        { name: 'Authentication__AllowedUserObjectId', value: approvedUserObjectId }
        { name: 'Authentication__ClientId', value: appClientId }
        {
          name: 'Authentication__ClientSecret'
          value: '@Microsoft.KeyVault(VaultName=${keyVaultName};SecretName=authentication-client-secret)'
        }
        { name: 'Authentication__Audience', value: apiAudience }
        { name: 'Authentication__Authority', value: 'https://login.microsoftonline.com/${tenantId}/v2.0' }
        { name: 'AzureOpenAI__Endpoint', value: 'https://${foundryName}.openai.azure.com' }
        { name: 'AzureOpenAI__Deployment', value: 'gpt-5.4-mini' }
        { name: 'AzureOpenAI__ModelVersion', value: '2026-03-17' }
        { name: 'AzureOpenAI__ApiVersion', value: openAiApiVersion }
        { name: 'Lake__ServiceUri', value: 'https://${lakeName}.dfs.core.windows.net' }
        { name: 'Lake__FileSystem', value: 'supplyguard-releases' }
        { name: 'Blob__ServiceUri', value: 'https://${evidenceName}.blob.core.windows.net' }
        { name: 'Blob__Container', value: 'supplyguard-evidence' }
        { name: 'Workflow__FunctionUrl', value: 'https://${functionName}.azurewebsites.net/api/workflows' }
        { name: 'Workflow__FunctionAudience', value: functionAudience }
        { name: 'Workflow__ApiBaseUrl', value: 'https://${appServiceName}.azurewebsites.net' }
        { name: 'Workflow__ApiAudience', value: apiAudience }
        { name: 'Workflow__ApiIdentityObjectId', value: '' }
        { name: 'Workflow__FunctionIdentityObjectId', value: '' }
        { name: 'Runtime__Geography', value: 'EU Data Zone' }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
      ]
    }
  }
}

resource scm 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: app
  name: 'scm'
  properties: { allow: true }
}
resource ftp 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: app
  name: 'ftp'
  properties: { allow: false }
}

output appServiceId string = app.id
output principalId string = app.identity.principalId
