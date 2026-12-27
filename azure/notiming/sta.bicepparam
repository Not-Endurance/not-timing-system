using 'main.bicep'

param environment = 'sta'

// Created by hand before this template. Judge builds contain the default host name, so the app keeps its name.
param planName = 'ASP-NTS-a843'
param webAppName = 'nts-nexus-warp-dev'

// Staging normally runs on Free. deploy.sh keeps the current tier unless it's told to switch.
param sku = 'F1'

param customDomain = 'app.sta.timing.no-company.eu'
param relyingPartyId = 'sta.timing.no-company.eu'

param emailProvider = 'brevo'
param emailSenderAddress = 'no-reply@sta.timing.no-company.eu'
