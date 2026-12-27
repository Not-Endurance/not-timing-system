param githubRepositories string[]

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'id-provisioner'
  location: resourceGroup().location
}

module signIn 'github-sign-in.bicep' = {
  name: 'provisioner-sign-in'
  params: {
    identityName: identity.name
    githubRepositories: githubRepositories
    githubEnvironment: 'infrastructure'
  }
}

output clientId string = identity.properties.clientId
output principalId string = identity.properties.principalId
