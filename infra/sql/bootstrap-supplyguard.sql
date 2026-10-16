/*
  Run this script from an operator workstation with private connectivity to
  sql-supplyguard-dev-def4.database.windows.net (for example, a VNet-connected
  jump host or an approved private-link SQL client). Do not run before the
  Bicep deployment has completed and the SQL private DNS link resolves.

  Replace the two bracketed managed-identity names with the runtime principals
  shown by `az webapp identity show` for app-supplyguard-dev-def4 and
  func-supplyguard-dev-def4. Execute as the Entra SQL administrator
  cdc201d6-d8e1-4293-8048-3ffd1462131c.
*/
CREATE USER [app-supplyguard-dev-def4] FROM EXTERNAL PROVIDER;
CREATE USER [func-supplyguard-dev-def4] FROM EXTERNAL PROVIDER;

ALTER ROLE db_datareader ADD MEMBER [app-supplyguard-dev-def4];
ALTER ROLE db_datawriter ADD MEMBER [app-supplyguard-dev-def4];
ALTER ROLE db_datareader ADD MEMBER [func-supplyguard-dev-def4];
ALTER ROLE db_datawriter ADD MEMBER [func-supplyguard-dev-def4];

/*
  The application performs its idempotent schema initialization on first Live
  startup. If organizational policy requires pre-provisioned DDL, run the
  reviewed migration bundle here before publishing code, then remove broad
  db_datawriter/db_datareader grants and replace them with the migration's
  least-privilege object grants.
*/
