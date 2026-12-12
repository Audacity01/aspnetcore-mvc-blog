using 'main.bicep'

// Placeholders: replace before deploying. The SQL admin is a Microsoft Entra user or group, never a password.
param appName = 'mvcblog'
param appServicePlanSku = 'B1'
param sqlAdminLogin = 'mvcblog-sql-admins'
param sqlAdminObjectId = '00000000-0000-0000-0000-000000000000'
param sqlAdminPrincipalType = 'Group'

// Leave empty on the first deployment; set it once the Key Vault secret exists (README, "Run on Azure").
param superAdminEmail = ''
