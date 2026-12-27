param webAppName string
param hostName string
param thumbprint string

resource binding 'Microsoft.Web/sites/hostNameBindings@2023-12-01' = {
  name: '${webAppName}/${hostName}'
  properties: {
    siteName: webAppName
    hostNameType: 'Verified'
    customHostNameDnsRecordType: 'CName'
    sslState: 'SniEnabled'
    thumbprint: thumbprint
  }
}
