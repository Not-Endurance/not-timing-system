// NoTiming in one environment. Deploy it with deploy.sh, which checks the live app first.
@allowed(['sta', 'prod'])
param environment string

param location string = resourceGroup().location

@allowed(['F1', 'B1'])
param sku string

param customDomain string

@description('Whether to serve the app from customDomain. deploy.sh turns it on when the tier and DNS allow it.')
param bindDomain bool = false

@description('Passkey relying-party ID, a parent domain of customDomain. Changing it invalidates every enrolled passkey.')
param relyingPartyId string

@allowed(['brevo', 'console', 'outbox'])
param emailProvider string

param emailSenderAddress string

@description('Settings that only this environment has. Never put a secret here.')
param extraSettings object = {}

var project = loadJsonContent('project.json').name
var webAppName = 'app-${project}-${environment}'

resource appIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: 'id-${project}-${environment}-app'
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    project: project
    environment: environment
    location: location
  }
}

module webApp 'modules/web-app.bicep' = {
  name: 'web-app'
  params: {
    planName: 'asp-${project}-${environment}'
    webAppName: webAppName
    location: location
    sku: sku
    runtime: 'DOTNETCORE|10.0'
    startupCommand: 'dotnet NoTiming.Shell.dll'
    customDomain: customDomain
    bindDomain: bindDomain
    identityId: appIdentity.id
    insightsId: monitoring.outputs.insightsId
  }
}

// NoTiming refuses to start unless its origin is a subdomain of the relying-party ID, so the ID has to follow the host.
// Without the domain it's the parent of the default host. Emailed codes work there, and passkeys don't.
var defaultHostName = webApp.outputs.defaultHostName
var activeRelyingPartyId = bindDomain ? relyingPartyId : substring(defaultHostName, indexOf(defaultHostName, '.') + 1)

module appSettings 'modules/app-settings.bicep' = {
  name: 'app-settings'
  params: {
    webAppName: webAppName
    keyVaultName: 'kv-${project}-${environment}'
    settings: {
      ASPNETCORE_ENVIRONMENT: environment == 'prod' ? 'Production' : 'Staging'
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
