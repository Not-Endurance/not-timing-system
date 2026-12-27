// The foundation of an environment, deployed by the "Create environment" workflow. It creates what the environment's own
// deploy identity needs but must not manage itself: the resource group, the identities and their roles. Everything else in the environment comes from the project's main.bicep.
targetScope = 'subscription'

@description('Project name as used in resource names, for example notiming.')
param project string

@allowed(['sta', 'prod'])
param environment string

param location string = 'westeurope'

@description('The repository as owner/name and as owner@id/name@id. The letter case must match GitHub.')
param githubRepositories string[]

@description('GitHub environment that the deploy jobs run in.')
param githubEnvironment string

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
    githubRepositories: githubRepositories
    githubEnvironment: githubEnvironment
  }
}

@description('Saved as AZURE_CLIENT_ID on the GitHub environment.')
output deployClientId string = access.outputs.deployClientId
