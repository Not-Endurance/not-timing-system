using 'main.bicep'

param environment = 'prod'
param sku = 'B1'

param customDomain = 'app.timing.no-company.eu'
param relyingPartyId = 'timing.no-company.eu'

param emailProvider = 'brevo'
param emailSenderAddress = 'no-reply@no-company.eu'
