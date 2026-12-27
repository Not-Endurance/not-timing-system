// NoTiming in one environment. Deploy it with ../deploy.sh, which checks the live app first.
@allowed(['sta', 'prd'])
param environment string

param location string = resourceGroup().location
param planName string
param webAppName string

@allowed(['F1', 'B1'])
param sku string

@description('Host name of the app on a paid tier.')
param customDomain string

@description('Passkey relying-party ID, a parent domain of customDomain. Changing it invalidates every enrolled passkey.')
param relyingPartyId string

@allowed(['brevo', 'console', 'outbox'])
param emailProvider string

param emailSenderAddress string
param keyVaultName string = 'kv-notiming-${environment}'

@description('Settings that only this environment has. Never put a secret here.')
param extraSettings object = {}

resource appIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: 'id-notiming-${environment}-app'
}

module monitoring '../modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    project: 'notiming'
    environment: environment
    location: location
  }
}

module webApp '../modules/web-app.bicep' = {
  name: 'web-app'
  params: {
    planName: planName
    webAppName: webAppName
    location: location
    sku: sku
    runtime: 'DOTNETCORE|10.0'
    startupCommand: 'dotnet NoTiming.Shell.dll'
    customDomain: customDomain
    identityId: appIdentity.id
    insightsId: monitoring.outputs.insightsId
  }
}

// NoTiming refuses to start unless its origin is a subdomain of the relying-party ID, so the ID has to follow the host.
// On the Free tier it's the parent of the default host. Emailed codes work there, and passkeys don't.
var defaultHostName = webApp.outputs.defaultHostName
var activeRelyingPartyId = sku == 'F1' ? substring(defaultHostName, indexOf(defaultHostName, '.') + 1) : relyingPartyId

module appSettings '../modules/app-settings.bicep' = {
  name: 'app-settings'
  params: {
    webAppName: webAppName
    keyVaultName: keyVaultName
    settings: {
      ASPNETCORE_ENVIRONMENT: environment == 'prd' ? 'Production' : 'Staging'
      Authentication__AppOrigin: 'https://${webApp.outputs.hostName}'
      Authentication__RelyingPartyId: activeRelyingPartyId
      Authentication__EmailProvider: emailProvider
      Authentication__EmailSenderAddress: emailSenderAddress
      APPLICATIONINSIGHTS_CONNECTION_STRING: monitoring.outputs.connectionString
      ApplicationInsightsAgent_EXTENSION_VERSION: '~3'
    }
    keyVaultReferences: {
      MONGO_CONNECTION_STRING: 'mongo-connection-string'
      Authentication__CodeSecret: 'authentication-code-secret'
      Authentication__BrevoApiKey: 'brevo-api-key'
    }
    extraSettings: extraSettings
  }
}
