// Azure hosting for aspnetcore-mvc-blog: App Service (Linux) with a system-assigned managed identity, Azure SQL
// serverless with Microsoft Entra-only authentication, a private Blob container for images, Key Vault (RBAC) for
// the one secret, and Application Insights on Log Analytics.
//
// Validated in CI (bicep build and lint); not continuously deployed. See README "Run on Azure".

targetScope = 'resourceGroup'

@description('Short name used in every resource name: lower-case letters and digits.')
@minLength(3)
@maxLength(12)
param appName string = 'mvcblog'

@description('Azure region. Defaults to the resource group location.')
param location string = resourceGroup().location

@description('App Service plan SKU. B1 is the smallest dedicated Linux tier.')
@allowed([
  'B1'
  'B2'
  'S1'
  'P0v3'
])
param appServicePlanSku string = 'B1'

@description('Display name of the Microsoft Entra user or group that administers the SQL server.')
param sqlAdminLogin string

@description('Object ID of that Microsoft Entra user or group.')
param sqlAdminObjectId string

@description('Whether sqlAdminObjectId is a user or a group.')
@allowed([
  'User'
  'Group'
])
param sqlAdminPrincipalType string = 'Group'

@description('E-mail of the first SuperAdmin. Leave empty to skip seeding; set it only after the Key Vault secret exists.')
param superAdminEmail string = ''

var suffix = uniqueString(resourceGroup().id, appName)
var names = {
  logs: 'log-${appName}-${suffix}'
  insights: 'appi-${appName}-${suffix}'
  // 3 to 24 lower-case letters and digits: 'st' + at most 9 + 13 = 24, a length the compiler can check
  // (take() over the whole name gave warning BCP334).
  storage: 'st${take(replace(toLower(appName), '-', ''), 9)}${suffix}'
  vault: take('kv-${appName}-${suffix}', 24)
  sql: 'sql-${appName}-${suffix}'
  database: 'sqldb-${appName}'
  plan: 'asp-${appName}-${suffix}'
  web: 'app-${appName}-${suffix}'
}

// Key Vault secret holding the first SuperAdmin password. Bicep never sets its value (README, "Run on Azure").
var superAdminPasswordSecretName = 'seed-superadmin-password'

// Built-in role definition IDs.
var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
var keyVaultSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: names.logs
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
}

resource insights 'Microsoft.Insights/components@2020-02-02' = {
  name: names.insights
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
  }
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: names.storage
  location: location
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    allowBlobPublicAccess: false
    // Entra ID only: the app uses its managed identity, so no account key is ever handed out.
    allowSharedKeyAccess: false
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
}

resource imagesContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobService
  name: 'images'
  properties: {
    publicAccess: 'None'
  }
}

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: names.vault
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
  }
}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: names.sql
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      login: sqlAdminLogin
      sid: sqlAdminObjectId
      principalType: sqlAdminPrincipalType
      tenantId: subscription().tenantId
    }
  }
}

// App Service has no fixed outbound IP on B1 without VNet integration, so allow Azure services. A private
// endpoint plus VNet integration is the stricter (and costlier) option.
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource database 'Microsoft.Sql/servers/databases@2023-08-01' = {
  parent: sqlServer
  name: names.database
  location: location
  sku: {
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 1
  }
  properties: {
    // Serverless: pauses after an idle hour, so an unused demo costs storage only.
    autoPauseDelay: 60
    minCapacity: json('0.5')
    maxSizeBytes: 34359738368
    zoneRedundant: false
    requestedBackupStorageRedundancy: 'Local'
  }
}

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: names.plan
  location: location
  kind: 'linux'
  sku: {
    name: appServicePlanSku
  }
  properties: {
    reserved: true
  }
}

var baseAppSettings = [
  {
    name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
    value: insights.properties.ConnectionString
  }
  {
    // TLS ends at the App Service front end; trust its X-Forwarded-* headers.
    name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED'
    value: 'true'
  }
  {
    // Needs the db_ddladmin role for the app identity (README, "Run on Azure").
    name: 'Database__MigrateOnStartup'
    value: 'true'
  }
  {
    name: 'Storage__Provider'
    value: 'AzureBlob'
  }
  {
    name: 'Storage__AzureBlob__ServiceUri'
    value: storage.properties.primaryEndpoints.blob
  }
  {
    name: 'Storage__AzureBlob__ContainerName'
    value: imagesContainer.name
  }
]

var seedAppSettings = empty(superAdminEmail)
  ? []
  : [
      {
        name: 'Seed__SuperAdmin__Email'
        value: superAdminEmail
      }
      {
        // A Key Vault reference: App Service resolves it with the managed identity at startup.
        name: 'Seed__SuperAdmin__Password'
        value: '@Microsoft.KeyVault(VaultName=${vault.name};SecretName=${superAdminPasswordSecretName})'
      }
    ]

resource web 'Microsoft.Web/sites@2024-04-01' = {
  name: names.web
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      // Always On, and a health check that touches the database, would wake the serverless database every few
      // minutes and keep it billing around the clock. The cost is a slow first request after an idle period.
      alwaysOn: false
      http20Enabled: true
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      healthCheckPath: '/health/live'
      appSettings: concat(baseAppSettings, seedAppSettings)
      connectionStrings: [
        {
          // No password: the managed identity signs in to Azure SQL through Microsoft Entra ID.
          name: 'BlogDb'
          type: 'SQLAzure'
          connectionString: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${database.name};Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;Connect Timeout=60'
        }
      ]
    }
  }
}

// Least privilege: blob access on the images container only, secret reads on this vault only.
resource imagesWriter 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(imagesContainer.id, web.id, storageBlobDataContributorRoleId)
  scope: imagesContainer
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageBlobDataContributorRoleId)
    principalId: web.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource secretsReader 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(vault.id, web.id, keyVaultSecretsUserRoleId)
  scope: vault
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleId)
    principalId: web.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

output webAppName string = web.name
output webAppUrl string = 'https://${web.properties.defaultHostName}'
output webAppPrincipalId string = web.identity.principalId
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName string = database.name
output keyVaultName string = vault.name
output storageAccountName string = storage.name
