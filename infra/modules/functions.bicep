param location string
param tags object
param functionName string
param planId string
param subnetId string
param workflowStorageName string
param appServiceName string
param tenantId string
param apiAudience string
param functionAudience string
param appInsightsConnectionString string
var settings = {
  AzureWebJobsStorage__accountName: workflowStorageName
  AzureWebJobsStorage__credential: 'managedidentity'
  AzureWebJobsStorage__blobServiceUri: 'https://${workflowStorageName}.blob.core.windows.net'
  AzureWebJobsStorage__queueServiceUri: 'https://${workflowStorageName}.queue.core.windows.net'
  AzureWebJobsStorage__tableServiceUri: 'https://${workflowStorageName}.table.core.windows.net'
  Workflow__ApiAudience: apiAudience
  Authentication__TenantId: tenantId
  Workflow__ApiBaseUrl: 'https://${appServiceName}.azurewebsites.net'
  Workflow__FunctionAudience: functionAudience
  APPLICATIONINSIGHTS_CONNECTION_STRING: appInsightsConnectionString
}

resource functionApp 'Microsoft.Web/sites@2026-08-01' = {
  name: functionName
  location: location
  tags: tags
  kind: 'functionapp,linux'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: planId
    httpsOnly: true
    virtualNetworkSubnetId: subnetId
    functionAppConfig: {
      runtime: { name: 'dotnet-isolated', version: '8.0' }
      deployment: {
        storage: {
          type: 'blobContainer'
          value: 'https://${workflowStorageName}.blob.core.windows.net/deploymentpackage'
          authentication: { type: 'SystemAssignedIdentity' }
        }
      }
      scaleAndConcurrency: { maximumInstanceCount: 40, instanceMemoryMB: 2048 }
    }
    siteConfig: {
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      appSettings: [for setting in items(settings): { name: setting.key, value: setting.value }]
    }
  }
}
resource scm 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: functionApp
  name: 'scm'
  properties: { allow: false }
}
resource ftp 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: functionApp
  name: 'ftp'
  properties: { allow: false }
}
output functionId string = functionApp.id
output principalId string = functionApp.identity.principalId
output baseSettings object = settings
