param appName string
param functionName string
param apiPrincipalId string
param functionPrincipalId string
param functionClientId string
param functionAudience string
param tenantId string
param foundryName string
param bootstrapSql bool
param apiBaseSettings object
param functionBaseSettings object
param runDeploymentProbe bool = false

resource app 'Microsoft.Web/sites@2026-08-01' existing = { name: appName }
resource functions 'Microsoft.Web/sites@2026-08-01' existing = { name: functionName }

resource apiSettings 'Microsoft.Web/sites/config@2026-08-01' = {
  parent: app
  name: 'appsettings'
  properties: union(apiBaseSettings, {
    Workflow__ApiIdentityObjectId: apiPrincipalId
    Workflow__FunctionIdentityObjectId: functionPrincipalId
    Sql__ProvisionContainedIdentity: string(bootstrapSql)
    Diagnostics__RunDeploymentProbe: string(runDeploymentProbe)
  })
}
resource functionSettings 'Microsoft.Web/sites/config@2026-08-01' = {
  parent: functions
  name: 'appsettings'
  properties: union(functionBaseSettings, {
    Workflow__ApiIdentityObjectId: apiPrincipalId
    AzureOpenAI__Endpoint: 'https://${foundryName}.openai.azure.com'
    AzureOpenAI__Deployment: 'gpt-5.4-mini'
    AzureOpenAI__ModelVersion: '2026-03-17'
    AzureOpenAI__ApiVersion: '2024-10-21'
  })
}
resource functionAuthentication 'Microsoft.Web/sites/config@2026-08-01' = {
  parent: functions
  name: 'authsettingsV2'
  properties: {
    platform: { enabled: true }
    globalValidation: {
      requireAuthentication: true
      unauthenticatedClientAction: 'Return401'
    }
    identityProviders: {
      azureActiveDirectory: {
        enabled: true
        registration: {
          clientId: functionClientId
          openIdIssuer: 'https://sts.windows.net/${tenantId}/'
        }
        validation: { allowedAudiences: [functionAudience, functionClientId] }
      }
    }
    httpSettings: { requireHttps: true }
  }
}
