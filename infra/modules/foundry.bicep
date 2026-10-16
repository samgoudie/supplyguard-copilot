param location string
param tags object
param accountName string
param subnetId string
param privateEndpointSubnetId string
param privateDnsZoneId string
param primaryModelVersion string = '2026-03-17'
param comparatorModelVersion string = '2025-08-07'
resource account 'Microsoft.CognitiveServices/accounts@2026-09-01' = {
  name: accountName
  location: location
  tags: tags
  kind: 'OpenAI'
  sku: { name: 'S0' }
  properties: {
    customSubDomainName: accountName
    publicNetworkAccess: 'Disabled'
    networkAcls: { defaultAction: 'Deny', virtualNetworkRules: [{ id: subnetId }] }
  }
}
resource endpoint 'Microsoft.Network/privateEndpoints@2026-05-01' = {
  dependsOn: [comparator]
  name: '${accountName}-pe'
  location: location
  tags: tags
  properties: {
    subnet: { id: privateEndpointSubnetId }
    privateLinkServiceConnections: [
      { name: 'openai', properties: { privateLinkServiceId: account.id, groupIds: ['account'] } }
    ]
  }
}
resource zoneGroup 'Microsoft.Network/privateEndpoints/privateDnsZoneGroups@2026-05-01' = {
  parent: endpoint
  name: 'default'
  properties: { privateDnsZoneConfigs: [{ name: 'openai', properties: { privateDnsZoneId: privateDnsZoneId } }] }
}
resource primary 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: account
  name: 'gpt-5.4-mini'
  sku: { name: 'DataZoneStandard', capacity: 50 }
  properties: {
    model: { format: 'OpenAI', name: 'gpt-5.4-mini', version: primaryModelVersion }
    raiPolicyName: 'Microsoft.Default'
  }
}
resource comparator 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  dependsOn: [primary]
  parent: account
  name: 'gpt-5-mini'
  sku: { name: 'DataZoneStandard', capacity: 50 }
  properties: {
    model: { format: 'OpenAI', name: 'gpt-5-mini', version: comparatorModelVersion }
    raiPolicyName: 'Microsoft.Default'
  }
}
output accountId string = account.id
