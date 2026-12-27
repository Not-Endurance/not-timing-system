using 'main.bicep'

param environment = 'prd'

// Judge builds contain the default host name, so the app keeps its name.
// TODO: the live plan's name and tier aren't confirmed. deploy.sh stops while they differ from these.
param planName = 'asp-notiming-prd'
param webAppName = 'nts-warp-prod'
param sku = 'B1'

param customDomain = 'app.timing.no-company.eu'
param relyingPartyId = 'timing.no-company.eu'

param emailProvider = 'brevo'
param emailSenderAddress = 'no-reply@timing.no-company.eu'
