param location string
param tags object
param componentName string
param workspaceId string
resource appi 'Microsoft.Insights/components@2020-02-02' = {
  name: componentName
  location: location
  tags: tags
  kind: 'web'
  properties: { Application_Type: 'web', WorkspaceResourceId: workspaceId, DisableIpMasking: true }
}
output connectionString string = appi.properties.ConnectionString
