// The identity that the "Create environment" workflow uses to make resource groups and grant roles in them. It's
// created once per subscription by connect-github.sh, which an Owner runs. It can only be used from a job in the
// GitHub environment "infrastructure".
targetScope = 'subscription'

@description('The repository as owner/name and as owner@id/name@id. The letter case must match GitHub.')
param githubRepositories string[]

resource global 'Microsoft.Resources/resourceGroups@2024-03-01' existing = {
  name: 'rg-global'
}

module identity 'modules/provisioner-identity.bicep' = {
  name: 'provisioner-identity'
  scope: global
  params: {
    githubRepositories: githubRepositories
  }
}

var contributor = 'b24988ac-6180-42a0-ab88-20f7382dd24c'
var keyVaultSecretsUser = '4633458b-17de-408a-b874-0445c86b69e6'
var accessAdministrator = 'f58310d9-a9f6-439a-9e8d-f62e7b41a168'

resource createResources 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(subscription().id, 'provisioner', contributor)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', contributor)
    principalId: identity.outputs.principalId
    principalType: 'ServicePrincipal'
  }
}

// It may grant or remove only the two roles that bootstrap.bicep uses, and only for identities, never for people.
resource grantRoles 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(subscription().id, 'provisioner', accessAdministrator)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', accessAdministrator)
    principalId: identity.outputs.principalId
    principalType: 'ServicePrincipal'
    conditionVersion: '2.0'
    condition: '((!(ActionMatches{\'Microsoft.Authorization/roleAssignments/write\'})) OR (@Request[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {${contributor}, ${keyVaultSecretsUser}} AND @Request[Microsoft.Authorization/roleAssignments:PrincipalType] ForAnyOfAnyValues:StringEqualsIgnoreCase {\'ServicePrincipal\'})) AND ((!(ActionMatches{\'Microsoft.Authorization/roleAssignments/delete\'})) OR (@Resource[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {${contributor}, ${keyVaultSecretsUser}} AND @Resource[Microsoft.Authorization/roleAssignments:PrincipalType] ForAnyOfAnyValues:StringEqualsIgnoreCase {\'ServicePrincipal\'}))'
  }
}

output clientId string = identity.outputs.clientId
