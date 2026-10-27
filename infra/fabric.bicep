targetScope = 'resourceGroup'

@allowed(['swedencentral'])
param location string = 'swedencentral'
param capacityName string = 'fabsgdevdef4'
param administrator string
param publisherObjectId string
param lakeName string = 'stsglakedevdef4'
param containerName string = 'fabric-serving'

resource capacity 'Microsoft.Fabric/capacities@2023-11-01' = {
  name: capacityName
  location: location
  tags: {
    application: 'SupplyGuard'
    environment: 'dev'
    classification: 'generated-scenario-only'
    lifecycle: 'pause-after-validation'
  }
  sku: {
    name: 'F2'
    tier: 'Fabric'
  }
  properties: {
    administration: {
      members: [administrator]
    }
  }
}

resource lake 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: lakeName
}

resource blobs 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' existing = {
  parent: lake
  name: 'default'
}

resource serving 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobs
  name: containerName
  properties: {
    publicAccess: 'None'
    metadata: {
      classification: 'generated-scenario-only'
      application: 'SupplyGuard'
    }
  }
}

var contributorRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', 'ba92f5b4-2d11-453d-a403-e96b0029c9fe')

resource publisher 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(serving.id, publisherObjectId, contributorRoleId)
  scope: serving
  properties: {
    principalId: publisherObjectId
    principalType: 'User'
    roleDefinitionId: contributorRoleId
  }
}

output capacityResourceId string = capacity.id
output servingContainerResourceId string = serving.id
