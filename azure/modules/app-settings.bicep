// Writes the complete list of app settings. Azure removes every setting that isn't in it, which is why deploy.sh
// stops when the live app has a setting that the template doesn't.
param webAppName string
param keyVaultName string

@description('Plain settings.')
param settings object

@description('Settings read from Key Vault: setting name to the name of the vault entry.')
param keyVaultReferences object

@description('Settings that only one environment has.')
param extraSettings object

var vaultUri = 'https://${keyVaultName}${az.environment().suffixes.keyvaultDns}'
var references = mapValues(keyVaultReferences, entry => '@Microsoft.KeyVault(SecretUri=${vaultUri}/secrets/${entry}/)')

resource app 'Microsoft.Web/sites@2023-12-01' existing = {
  name: webAppName

  resource appSettings 'config' = {
    name: 'appsettings'
    properties: union(extraSettings, settings, references)
  }
}
