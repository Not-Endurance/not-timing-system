using 'main.bicep'

param environment = 'sta'

// Staging normally runs on Free. deploy.sh keeps the current tier unless it's told to switch.
param sku = 'F1'

param customDomain = 'app.sta.timing.no-company.eu'
param relyingPartyId = 'sta.timing.no-company.eu'

param emailProvider = 'brevo'
param emailSenderAddress = 'no-reply@no-company.eu'
