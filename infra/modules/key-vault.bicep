param location string
param tags object
param vaultName string
param tenantId string
@secure()
param clientSecret string

resource vault 'Microsoft.KeyVault/vaults@2026-05-15' = {
  name: vaultName
  location: location
  tags: tags
  properties: {
    sku: { family: 'A', name: 'standard' }
    tenantId: tenantId
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
    networkAcls: { defaultAction: 'Allow', bypass: 'AzureServices' }
  }
}
resource oidcSecret 'Microsoft.KeyVault/vaults/secrets@2026-05-15' = if (!empty(clientSecret)) {
  parent: vault
  name: 'authentication-client-secret'
  properties: { value: clientSecret }
}
output vaultId string = vault.id
output vaultName string = vault.name
