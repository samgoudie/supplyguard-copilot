param location string
param tags object
param planName string

resource plan 'Microsoft.Web/serverfarms@2026-08-01' = {
  name: planName
  location: location
  tags: tags
  sku: { name: 'B1', tier: 'Basic', size: 'B1', family: 'B', capacity: 1 }
  kind: 'linux'
  properties: { reserved: true }
}

resource functionsPlan 'Microsoft.Web/serverfarms@2026-08-01' = {
  name: 'asp-supplyguard-fc1-def4'
  location: location
  tags: tags
  sku: { name: 'FC1', tier: 'FlexConsumption', size: 'FC1', family: 'FC', capacity: 0 }
  kind: 'functionapp'
  properties: { reserved: true }
}

output planId string = plan.id
output functionsPlanId string = functionsPlan.id
