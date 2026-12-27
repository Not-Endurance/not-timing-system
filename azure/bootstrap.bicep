// One-time setup of an environment, run by a person with Owner on the subscription.
// It creates what the deploy workflow needs but must not manage itself: the resource group, the identities and
// their roles. Everything else in the environment comes from the project's main.bicep.
targetScope = 'subscription'

@description('Project name as used in resource names, for example notiming.')
param project string

@allowed(['sta', 'prd'])
param environment string

param location string = 'westeurope'

@description('GitHub repository that deploys this environment, as owner/name. The letter case must match GitHub.')
param githubRepository string

@description('GitHub environment that the deploy jobs run in.')
param githubEnvironment string

@description('Key Vault names are global. Override this if the default is taken.')
param keyVaultName string = 'kv-${project}-${environment}'

resource group 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: 'rg-${project}-${environment}'
  location: location
  tags: {
    project: project
    environment: environment
  }
}

module access 'modules/environment-access.bicep' = {
  name: 'environment-access'
  scope: group
  params: {
    project: project
    environment: environment
    location: location
    githubRepository: githubRepository
    githubEnvironment: githubEnvironment
    keyVaultName: keyVaultName
  }
}

@description('Set these three as variables on the GitHub environment.')
output AZURE_CLIENT_ID string = access.outputs.deployClientId
output AZURE_TENANT_ID string = subscription().tenantId
output AZURE_SUBSCRIPTION_ID string = subscription().subscriptionId
