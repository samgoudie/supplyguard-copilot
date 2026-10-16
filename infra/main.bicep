targetScope = 'subscription'

@minLength(1)
param environmentName string
@minLength(1)
param location string
param sessionId string
param deployedBy string
param createdAt string
param deployerObjectId string
param tenantId string = subscription().tenantId
param approvedUserObjectId string
param appClientId string
param sqlEntraAdminObjectId string
param sqlEntraAdminName string
param sqlEntraAdminType string = 'User'
param apiAudience string
param functionAudience string
param functionClientId string
@description('Temporary private SQL bootstrap only. Restore false immediately after contained-user provisioning.')
param bootstrapSql bool = false
param runDeploymentProbe bool = false
param openAiApiVersion string = '2024-10-21'

var names = {
  rg: 'rg-supplyguard-dev-def4'
  app: 'app-supplyguard-dev-def4'
  functions: 'func-supplyguard-dev-def4'
  sql: 'sql-supplyguard-dev-def4'
  lake: 'stsglakedevdef4'
  evidence: 'stsgevidencedevdef4'
  workflow: 'stsgworkflowdevdef4'
  foundry: 'ai-supplyguard-dev-def4'
  kv: 'kv-supplyguard-dev-def4'
  log: 'log-supplyguard-dev-def4'
  appi: 'appi-supplyguard-dev-def4'
  vnet: 'vnet-supplyguard-dev-def4'
}

var tags = {
  'app-onboard-skill': 'true'
  'app-onboard-session-id': sessionId
  'created-at': createdAt
  environment: environmentName
  'deployed-by': deployedBy
}

resource rg 'Microsoft.Resources/resourceGroups@2023-07-01' = {
  name: names.rg
  location: location
  tags: tags
}

module network './modules/network.bicep' = {
  name: 'network'
  scope: rg
  params: { location: location, tags: tags, vnetName: names.vnet }
}

module logAnalytics './modules/log-analytics.bicep' = {
  name: 'logAnalytics'
  scope: rg
  params: { location: location, tags: tags, workspaceName: names.log }
}

module appInsights './modules/application-insights.bicep' = {
  name: 'applicationInsights'
  scope: rg
  params: { location: location, tags: tags, componentName: names.appi, workspaceId: logAnalytics.outputs.workspaceId }
}

module keyVault './modules/key-vault.bicep' = {
  name: 'keyVault'
  scope: rg
  params: {
    location: location
    tags: tags
    vaultName: names.kv
    tenantId: tenantId
    privateEndpointSubnetId: network.outputs.privateEndpointSubnetId
    privateDnsZoneId: network.outputs.vaultPrivateDnsZoneId
  }
}

module lake './modules/storage-lake.bicep' = {
  name: 'lakeStorage'
  scope: rg
  params: {
    location: location
    tags: tags
    accountName: names.lake
    subnetId: network.outputs.appSubnetId
    fileSystemName: 'supplyguard-releases'
  }
}

module evidence './modules/storage-evidence.bicep' = {
  name: 'evidenceStorage'
  scope: rg
  params: {
    location: location
    tags: tags
    accountName: names.evidence
    subnetId: network.outputs.appSubnetId
    containerName: 'supplyguard-evidence'
  }
}

module workflow './modules/storage-workflow.bicep' = {
  name: 'workflowStorage'
  scope: rg
  params: { location: location, tags: tags, accountName: names.workflow, subnetId: network.outputs.functionSubnetId }
}

module sql './modules/sql.bicep' = {
  name: 'sql'
  scope: rg
  params: {
    location: location
    tags: tags
    serverName: names.sql
    databaseName: 'SupplyGuard'
    adminObjectId: bootstrapSql ? app.outputs.principalId : sqlEntraAdminObjectId
    adminName: bootstrapSql ? names.app : sqlEntraAdminName
    adminType: bootstrapSql ? 'Application' : sqlEntraAdminType
    privateDnsZoneId: network.outputs.sqlPrivateDnsZoneId
    privateEndpointSubnetId: network.outputs.privateEndpointSubnetId
  }

}
module storageNetwork './modules/storage-private-network.bicep' = {
    name: 'storagePrivateNetwork'
    scope: rg
    dependsOn: [lake, evidence, workflow]
    params: {
      location: location
      tags: tags
      vnetId: network.outputs.vnetId
      privateEndpointSubnetId: network.outputs.privateEndpointSubnetId
      lakeName: names.lake
      evidenceName: names.evidence
      workflowName: names.workflow
    }
  }

module foundry './modules/foundry.bicep' = {
  name: 'foundry'
  scope: rg
  params: {
    location: location
    tags: tags
    accountName: names.foundry
    subnetId: network.outputs.appSubnetId
    privateEndpointSubnetId: network.outputs.privateEndpointSubnetId
    privateDnsZoneId: network.outputs.openAiPrivateDnsZoneId
    primaryModelVersion: '2026-03-17'
    comparatorModelVersion: '2025-08-07'
  }
}

module plan './modules/app-service-plan.bicep' = {
  name: 'computePlan'
  scope: rg
  params: { location: location, tags: tags, planName: 'asp-supplyguard-dev-def4' }
}

module app './modules/app-service.bicep' = {
  name: 'apiApp'
  scope: rg
  params: {
    location: location
    tags: tags
    appServiceName: names.app
    appServicePlanId: plan.outputs.planId
    subnetId: network.outputs.appSubnetId
    keyVaultName: names.kv
    appInsightsConnectionString: appInsights.outputs.connectionString
    sqlServerName: names.sql
    lakeName: names.lake
    evidenceName: names.evidence
    functionName: names.functions
    foundryName: names.foundry
    tenantId: tenantId
    approvedUserObjectId: approvedUserObjectId
    appClientId: appClientId
    apiAudience: apiAudience
    functionAudience: functionAudience
    openAiApiVersion: openAiApiVersion
  }
}

module functions './modules/functions.bicep' = {
  name: 'durableFunctions'
  scope: rg
  params: {
    location: location
    tags: tags
    functionName: names.functions
    planId: plan.outputs.functionsPlanId
    subnetId: network.outputs.functionSubnetId
    workflowStorageName: names.workflow
    appServiceName: names.app
    tenantId: tenantId
    apiAudience: apiAudience
    functionAudience: functionAudience
    appInsightsConnectionString: appInsights.outputs.connectionString
  }
}

module roles './modules/role-assignments.bicep' = {
  name: 'roleAssignments'
  scope: rg
  dependsOn: [keyVault, lake, evidence, workflow, foundry, app, functions]
  params: {
    deployerObjectId: deployerObjectId
    apiPrincipalId: app.outputs.principalId
    functionPrincipalId: functions.outputs.principalId
    keyVaultName: names.kv
    lakeName: names.lake
    evidenceName: names.evidence
    workflowName: names.workflow
    foundryName: names.foundry
  }

}
module runtime './modules/runtime-settings.bicep' = {
    name: 'runtimeIdentityWiring'
    scope: rg
    dependsOn: [roles]
    params: {
      appName: names.app
      functionName: names.functions
      apiPrincipalId: app.outputs.principalId
      functionPrincipalId: functions.outputs.principalId
      functionClientId: functionClientId
      functionAudience: functionAudience
      tenantId: tenantId
      foundryName: names.foundry
      bootstrapSql: bootstrapSql
      runDeploymentProbe: runDeploymentProbe
      apiBaseSettings: app.outputs.baseSettings
      functionBaseSettings: functions.outputs.baseSettings
  }
}
