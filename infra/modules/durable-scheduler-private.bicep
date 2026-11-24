@description('New side-by-side Scheduler name. Verify that it does not identify an existing resource.')
@minLength(3)
@maxLength(64)
param schedulerName string

param location string = resourceGroup().location
param tags object = resourceGroup().tags

@description('Subnet for the new private endpoint.')
param privateEndpointSubnetId string

@description('Existing, verified Scheduler private DNS zone resource ID, linked to the Functions virtual network.')
param privateDnsZoneId string

@description('Object ID of the new Function App managed identity.')
param functionPrincipalId string

var taskHubName = 'supplyguard'
var dataContributorRoleId = '0ad04412-c4d5-4796-b79c-f76d14c8d402'

resource scheduler 'Microsoft.DurableTask/schedulers@2026-02-01' = {
  name: schedulerName
  location: location
  tags: tags
  properties: {
    ipAllowlist: []
    publicNetworkAccess: 'Disabled'
    sku: {
      name: 'Consumption'
    }
  }
}

resource taskHub 'Microsoft.DurableTask/schedulers/taskHubs@2026-02-01' = {
  parent: scheduler
  name: taskHubName
  properties: {}
}

resource schedulerAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(taskHub.id, functionPrincipalId, dataContributorRoleId)
  scope: taskHub
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', dataContributorRoleId)
    principalId: functionPrincipalId
    principalType: 'ServicePrincipal'
  }
}

resource privateEndpoint 'Microsoft.Network/privateEndpoints@2024-05-01' = {
  name: '${schedulerName}-scheduler-pe'
  location: location
  tags: tags
  properties: {
    subnet: {
      id: privateEndpointSubnetId
    }
    privateLinkServiceConnections: [
      {
        name: 'scheduler'
        properties: {
          privateLinkServiceId: scheduler.id
          groupIds: ['scheduler']
        }
      }
    ]
  }
}

resource privateDnsGroup 'Microsoft.Network/privateEndpoints/privateDnsZoneGroups@2024-05-01' = {
  parent: privateEndpoint
  name: 'default'
  properties: {
    privateDnsZoneConfigs: [
      {
        name: 'scheduler'
        properties: {
          privateDnsZoneId: privateDnsZoneId
        }
      }
    ]
  }
}

output schedulerResourceId string = scheduler.id
output taskHubResourceId string = taskHub.id
