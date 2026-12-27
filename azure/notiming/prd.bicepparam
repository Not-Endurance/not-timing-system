using 'main.bicep'

param environment = 'prd'

// Judge builds contain the default host name, so the app keeps its name.
// TODO: nts-warp-prod isn't in the NoCompany subscription, and its plan's name and tier aren't confirmed. It also runs a
// build from before NoTiming.Shell, which this template's startup command would stop from starting.
param planName = 'asp-notiming-prd'
param webAppName = 'nts-warp-prod'
param sku = 'B1'

param customDomain = 'app.timing.no-company.eu'
param relyingPartyId = 'timing.no-company.eu'

param emailProvider = 'brevo'
param emailSenderAddress = 'no-reply@no-company.eu'
