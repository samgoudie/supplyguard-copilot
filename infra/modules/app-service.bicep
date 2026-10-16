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
var settings = {
  ASPNETCORE_ENVIRONMENT: 'Production'
  ASPNETCORE_URLS: 'http://0.0.0.0:8080'
  Workflow__Profile: 'Live'
  ConnectionStrings__SupplyGuard: 'Server=tcp:${sqlServerName}.database.windows.net,1433;Database=SupplyGuard;Encrypt=True;TrustServerCertificate=False;Authentication=Active Directory Managed Identity'
  Authentication__TenantId: tenantId
  Authentication__AllowedUserObjectId: approvedUserObjectId
  Authentication__ClientId: appClientId
  Authentication__ClientSecret: '@Microsoft.KeyVault(VaultName=${keyVaultName};SecretName=authentication-client-secret)'
  Authentication__Audience: apiAudience
  Authentication__Authority: 'https://login.microsoftonline.com/${tenantId}/v2.0'
  AzureOpenAI__Endpoint: 'https://${foundryName}.openai.azure.com'
  AzureOpenAI__Deployment: 'gpt-5.4-mini'
  AzureOpenAI__ModelVersion: '2026-03-17'
  AzureOpenAI__ApiVersion: openAiApiVersion
  Lake__ServiceUri: 'https://${lakeName}.dfs.core.windows.net'
  Lake__FileSystem: 'supplyguard-releases'
  Blob__ServiceUri: 'https://${evidenceName}.blob.core.windows.net'
  Blob__Container: 'supplyguard-evidence'
  Workflow__FunctionUrl: 'https://${functionName}.azurewebsites.net/api/workflows'
  Workflow__FunctionAudience: functionAudience
  Workflow__ApiBaseUrl: 'https://${appServiceName}.azurewebsites.net'
  Workflow__ApiAudience: apiAudience
  Runtime__Geography: 'EU Data Zone'
  APPLICATIONINSIGHTS_CONNECTION_STRING: appInsightsConnectionString
}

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
      appSettings: [for setting in items(settings): { name: setting.key, value: setting.value }]
    }
  }
}

resource scm 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: app
  name: 'scm'
  properties: { allow: false }
}
resource ftp 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: app
  name: 'ftp'
  properties: { allow: false }
}

output appServiceId string = app.id
output principalId string = app.identity.principalId
output baseSettings object = settings
