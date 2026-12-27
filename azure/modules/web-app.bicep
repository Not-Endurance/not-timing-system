// A Linux App Service plan with one web app. With bindDomain the app also gets its custom domain and a free
// managed certificate. That needs a paid tier, and DNS records that point at the app.
param planName string
param webAppName string
param location string

@allowed(['F1', 'B1'])
param sku string

param runtime string
param startupCommand string

param customDomain string

@description('Whether to bind customDomain. Its CNAME and asuid TXT records must exist first.')
param bindDomain bool

@description('Resource ID of the identity that reads Key Vault secrets.')
param identityId string

param insightsId string

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: planName
  location: location
  kind: 'linux'
  sku: {
    name: sku
  }
  properties: {
    reserved: true
  }
}

resource app 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: location
  kind: 'app,linux'
  tags: {
    // Links the app to its Application Insights in the portal.
    'hidden-link: /app-insights-resource-id': insightsId
  }
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    keyVaultReferenceIdentity: identityId
    siteConfig: {
      linuxFxVersion: runtime
      appCommandLine: startupCommand
      webSocketsEnabled: true
      alwaysOn: sku != 'F1'
    }
  }
}

// Azure issues a managed certificate only for a host that is already bound, so the binding is written twice: here
// without a certificate, and then with one. Leaving sslState out keeps an existing certificate binding on later runs.
resource binding 'Microsoft.Web/sites/hostNameBindings@2023-12-01' = if (bindDomain) {
  parent: app
  name: customDomain
  properties: {
    siteName: app.name
    hostNameType: 'Verified'
    customHostNameDnsRecordType: 'CName'
  }
}

resource certificate 'Microsoft.Web/certificates@2023-12-01' = if (bindDomain) {
  name: customDomain
  location: location
  properties: {
    serverFarmId: plan.id
    canonicalName: customDomain
  }
  dependsOn: [binding]
}

module tlsBinding 'tls-binding.bicep' = if (bindDomain) {
  name: 'tls-binding'
  params: {
    webAppName: app.name
    hostName: customDomain
    thumbprint: bindDomain ? certificate!.properties.thumbprint : ''
  }
}

output hostName string = bindDomain ? customDomain : app.properties.defaultHostName
output defaultHostName string = app.properties.defaultHostName
