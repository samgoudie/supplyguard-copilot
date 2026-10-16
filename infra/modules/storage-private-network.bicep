param location string
param tags object = resourceGroup().tags
param vnetId string
param privateEndpointSubnetId string
param lakeName string
param evidenceName string
param workflowName string

var services = ['blob', 'dfs', 'queue', 'table']
var connections = [
  { account: lakeName, service: 'dfs' }
  { account: lakeName, service: 'blob' }
  { account: evidenceName, service: 'blob' }
  { account: workflowName, service: 'blob' }
  { account: workflowName, service: 'queue' }
  { account: workflowName, service: 'table' }
]
resource zones 'Microsoft.Network/privateDnsZones@2024-06-01' = [for service in services: {
  name: 'privatelink.${service}.core.windows.net'
  location: 'global'
  tags: tags
}]
resource links 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2024-06-01' = [for (service, index) in services: {
  parent: zones[index]
  name: 'supplyguard-vnet'
  location: 'global'
  properties: { virtualNetwork: { id: vnetId }, registrationEnabled: false }
}]
resource endpoints 'Microsoft.Network/privateEndpoints@2026-05-01' = [for connection in connections: {
  name: '${connection.account}-${connection.service}-pe'
  location: location
  tags: tags
  properties: {
    subnet: { id: privateEndpointSubnetId }
    privateLinkServiceConnections: [
      {
        name: connection.service
        properties: {
          privateLinkServiceId: resourceId('Microsoft.Storage/storageAccounts', connection.account)
          groupIds: [connection.service]
        }
      }
    ]
  }
}]
resource zoneGroups 'Microsoft.Network/privateEndpoints/privateDnsZoneGroups@2026-05-01' = [for (connection, index) in connections: {
  parent: endpoints[index]
  name: 'default'
  properties: {
    privateDnsZoneConfigs: [
      { name: connection.service, properties: { privateDnsZoneId: zones[indexOf(services, connection.service)].id } }
    ]
  }
}]
