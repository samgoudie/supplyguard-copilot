param location string
param tags object
param vnetName string
output vnetId string = vnet.id
resource vnet 'Microsoft.Network/virtualNetworks@2026-05-01' = {
  name: vnetName
  location: location
  tags: tags
  properties: {
    addressSpace: { addressPrefixes: ['10.42.0.0/16'] }
    subnets: [
      {
        name: 'appservice'
        properties: {
          addressPrefix: '10.42.1.0/24'
          serviceEndpoints: [{ service: 'Microsoft.Storage' }, { service: 'Microsoft.CognitiveServices' }]
          delegations: [{ name: 'web', properties: { serviceName: 'Microsoft.Web/serverFarms' } }]
        }
      }
      {
        name: 'functions'
        properties: {
          addressPrefix: '10.42.2.0/24'
          serviceEndpoints: [{ service: 'Microsoft.Storage' }]
          delegations: [{ name: 'functions', properties: { serviceName: 'Microsoft.App/environments' } }]
        }
      }
      {
        name: 'private-endpoints'
        properties: { addressPrefix: '10.42.3.0/24', privateEndpointNetworkPolicies: 'Disabled' }
      }
    ]
  }
}
resource dns 'Microsoft.Network/privateDnsZones@2024-06-01' = {
  name: 'privatelink.database.windows.net'
  location: 'global'
  tags: tags
}
resource link 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2024-06-01' = {
  parent: dns
  name: 'supplyguard-vnet'
  location: 'global'
  properties: { virtualNetwork: { id: vnet.id }, registrationEnabled: false }
}
resource openAiDns 'Microsoft.Network/privateDnsZones@2024-06-01' = {
  name: 'privatelink.openai.azure.com'
  location: 'global'
  tags: tags
}
resource openAiLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2024-06-01' = {
  parent: openAiDns
  name: 'supplyguard-vnet'
  location: 'global'
  properties: { virtualNetwork: { id: vnet.id }, registrationEnabled: false }
}
output appSubnetId string = resourceId('Microsoft.Network/virtualNetworks/subnets', vnetName, 'appservice')
output functionSubnetId string = resourceId('Microsoft.Network/virtualNetworks/subnets', vnetName, 'functions')
output privateEndpointSubnetId string = resourceId(
  'Microsoft.Network/virtualNetworks/subnets',
  vnetName,
  'private-endpoints'
)
output sqlPrivateDnsZoneId string = dns.id
output openAiPrivateDnsZoneId string = openAiDns.id
resource vaultDns 'Microsoft.Network/privateDnsZones@2024-06-01' = {
  name: 'privatelink.vaultcore.azure.net'
  location: 'global'
  tags: tags
}
resource vaultLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2024-06-01' = {
  parent: vaultDns
  name: 'supplyguard-vnet'
  location: 'global'
  properties: { virtualNetwork: { id: vnet.id }, registrationEnabled: false }
}
output vaultPrivateDnsZoneId string = vaultDns.id
