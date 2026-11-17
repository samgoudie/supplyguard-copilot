@description('The single owner-approved Web IQ metering account; application hosting remains unchanged.')
param accountName string = 'webiq-supplyguard-dev-def4'

resource webIq 'Microsoft.WebIQ/accounts@2026-06-01-preview' = {
  name: accountName
  location: 'global'
  kind: 'WebIQ.Grounding'
  sku: {
    name: 'G3'
  }
  properties: {
    statisticsEnabled: false
  }
}

output accountResourceId string = webIq.id
