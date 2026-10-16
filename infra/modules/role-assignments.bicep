param deployerObjectId string
param apiPrincipalId string
param functionPrincipalId string
param keyVaultName string
param lakeName string
param evidenceName string
param workflowName string
param foundryName string

resource keyVault 'Microsoft.KeyVault/vaults@2026-05-15' existing = { name: keyVaultName }
resource lake 'Microsoft.Storage/storageAccounts@2026-09-01' existing = { name: lakeName }
resource evidence 'Microsoft.Storage/storageAccounts@2026-09-01' existing = { name: evidenceName }
resource workflow 'Microsoft.Storage/storageAccounts@2026-09-01' existing = { name: workflowName }
resource foundry 'Microsoft.CognitiveServices/accounts@2026-09-01' existing = { name: foundryName }

var kvOfficer = 'b86a8fe4-44ce-4948-aee5-eccb2c155cd7'
var kvUser = '4633458b-17de-408a-b874-0445c86b69e6'
var blobContributor = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
var blobOwner = 'b7e6dc6d-f1e8-4753-8033-0f276bb0955b'
var queueContributor = '974c5e8b-45b9-4653-ba55-5f855dd0fb88'
var tableContributor = '0a9a7e1f-b9d0-4cc4-a60d-0319b160aaa3'
var openAiUser = '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'

resource deployer 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, deployerObjectId, kvOfficer)
  scope: keyVault
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvOfficer)
    principalId: deployerObjectId
    principalType: 'User'
  }
}
resource apiKv 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, apiPrincipalId, kvUser)
  scope: keyVault
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvUser)
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource apiLake 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(lake.id, apiPrincipalId, blobContributor)
  scope: lake
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', blobContributor)
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource apiEvidence 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(evidence.id, apiPrincipalId, blobContributor)
  scope: evidence
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', blobContributor)
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource functionKv 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, functionPrincipalId, kvUser)
  scope: keyVault
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvUser)
    principalId: functionPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource functionBlob 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(workflow.id, functionPrincipalId, blobOwner)
  scope: workflow
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', blobOwner)
    principalId: functionPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource functionQueue 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(workflow.id, functionPrincipalId, queueContributor)
  scope: workflow
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', queueContributor)
    principalId: functionPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource functionTable 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(workflow.id, functionPrincipalId, tableContributor)
  scope: workflow
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', tableContributor)
    principalId: functionPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource apiOpenAi 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(foundry.id, apiPrincipalId, openAiUser)
  scope: foundry
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', openAiUser)
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
  }
}
resource functionOpenAi 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
    name: guid(foundry.id, functionPrincipalId, openAiUser)
    scope: foundry
    properties: {
      roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', openAiUser)
      principalId: functionPrincipalId
      principalType: 'ServicePrincipal'
  }
}
