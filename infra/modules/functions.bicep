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
      scaleAndConcurrency: { maximumInstanceCount: 10, instanceMemoryMB: 2048 }
    }
    siteConfig: {
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      appSettings: [
        { name: 'FUNCTIONS_WORKER_RUNTIME', value: 'dotnet-isolated' }
        { name: 'FUNCTIONS_EXTENSION_VERSION', value: '~4' }
        { name: 'FUNCTIONS_WORKER_RUNTIME_VERSION', value: '8.0' }
        { name: 'AzureWebJobsStorage__accountName', value: workflowStorageName }
        { name: 'AzureWebJobsStorage__credential', value: 'managedidentity' }
        { name: 'AzureWebJobsStorage__blobServiceUri', value: 'https://${workflowStorageName}.blob.core.windows.net' }
        { name: 'AzureWebJobsStorage__queueServiceUri', value: 'https://${workflowStorageName}.queue.core.windows.net' }
        { name: 'AzureWebJobsStorage__tableServiceUri', value: 'https://${workflowStorageName}.table.core.windows.net' }
        { name: 'Workflow__ApiAudience', value: apiAudience }
        { name: 'Workflow__ApiIdentityObjectId', value: '' }
        { name: 'Authentication__TenantId', value: tenantId }
        { name: 'Workflow__ApiBaseUrl', value: 'https://${appServiceName}.azurewebsites.net' }
        { name: 'Workflow__FunctionAudience', value: functionAudience }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
      ]
    }
  }
}
resource scm 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: functionApp
  name: 'scm'
  properties: { allow: true }
}
resource ftp 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2026-08-01' = {
  parent: functionApp
  name: 'ftp'
  properties: { allow: false }
}
output functionId string = functionApp.id
output principalId string = functionApp.identity.principalId
