@secure()
param clientSecret string
resource vault 'Microsoft.KeyVault/vaults@2026-05-15' existing = {
  name: 'kv-supplyguard-dev-def4'
}
resource secret 'Microsoft.KeyVault/vaults/secrets@2026-05-15' = {
  parent: vault
  name: 'authentication-client-secret'
  properties: { value: clientSecret }
}
