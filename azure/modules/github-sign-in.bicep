// Lets jobs in one GitHub environment sign in as an identity, without a stored password.
param identityName string

@description('The repository in both forms that GitHub can put in its tokens: owner/name and owner@id/name@id. Which one it uses depends on the age and settings of the repository.')
param githubRepositories string[]

param githubEnvironment string

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: identityName
}

// Azure refuses to add two of these to an identity at the same time.
@batchSize(1)
resource credentials 'Microsoft.ManagedIdentity/userAssignedIdentities/federatedIdentityCredentials@2023-01-31' = [
  for repository in githubRepositories: {
    parent: identity
    name: replace(replace(repository, '/', '-'), '@', '-')
    properties: {
      issuer: 'https://token.actions.githubusercontent.com'
      subject: 'repo:${repository}:environment:${githubEnvironment}'
      audiences: ['api://AzureADTokenExchange']
    }
  }
]
