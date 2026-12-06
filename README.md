# AgriTraceability HashChain

Initial project structure for an agricultural product traceability system using hash-chain integrity.

## Structure

- `frontend/`: React, TypeScript, and Vite client.
- `backend/`: ASP.NET Core Clean Architecture solution.
- `docs/`: Requirements, architecture, database, API, diagrams, research, and testing documents.
- `docker/`: Container build definitions.

## Development

Frontend setup and build instructions will be completed after feature implementation.

### Backend

Requires the .NET 8 SDK. From the repository root:

```powershell
cd backend
dotnet run --project .\src\AgriTraceability.API\AgriTraceability.API.csproj --launch-profile http
```

In Development, Swagger UI is available at `http://localhost:5180/swagger` and the health endpoint at `http://localhost:5180/health`.
Run the backend tests with:

```powershell
dotnet test .\AgriTraceability.sln
```

Configure SQL Server through `ConnectionStrings__SqlServer` and provide `Jwt__SecretKey` through environment variables or a secret manager before starting the API. The JWT key must contain at least 32 UTF-8 bytes; never commit it. The default access-token lifetime is 15 minutes and the refresh-token lifetime is 7 days. SQL integration tests use `AGRI_TEST_SQLSERVER_CONNECTION` and require a dedicated database whose name ends in `_Test`; API-hosted integration tests also require `ConnectionStrings__SqlServer` and a test-only `Jwt__SecretKey`.

The API reads its checkpoint store from `Minio__Endpoint`, `Minio__Bucket`, `Minio__AccessKey`, `Minio__SecretKey`, and `Minio__UseSsl`. Do not reuse production credentials for local testing. Real MinIO integration tests additionally require `AGRI_TEST_MINIO_ENDPOINT`, `AGRI_TEST_MINIO_BUCKET`, `AGRI_TEST_MINIO_ACCESS_KEY`, and `AGRI_TEST_MINIO_SECRET_KEY`, along with the dedicated test SQL connection. They do not create buckets automatically; provision an isolated test bucket before running them:

For a standalone local MinIO installation, start the server with a dedicated test data directory and test-only credentials, then explicitly create the test bucket:

```powershell
# Terminal 1; keep this data directory and credentials local to testing.
$env:MINIO_ROOT_USER = '<local-test-only-user>'
$env:MINIO_ROOT_PASSWORD = '<local-test-only-password>'
minio.exe server C:\minio-stage6-test-data --console-address ':9001'

# Terminal 2.
mc.exe alias set stage6 http://localhost:9000 $env:MINIO_ROOT_USER $env:MINIO_ROOT_PASSWORD
mc.exe mb stage6/agritraceability-stage6-test
```

Set the `AGRI_TEST_MINIO_ACCESS_KEY` and `AGRI_TEST_MINIO_SECRET_KEY` values to credentials authorized for that test bucket (test-only root credentials may be used for a disposable local server only). Never point the test data directory, bucket, or credentials at production.

```powershell
$env:AGRI_TEST_SQLSERVER_CONNECTION = 'Server=(localdb)\MSSQLLocalDB;Database=AgriTraceability_Stage6_MinIO_Run_Test;Integrated Security=true;TrustServerCertificate=true'
$env:ConnectionStrings__SqlServer = $env:AGRI_TEST_SQLSERVER_CONNECTION
$env:Jwt__SecretKey = '<local-test-only-key-with-at-least-32-UTF-8-bytes>'
$env:AGRI_TEST_MINIO_ENDPOINT = 'localhost:9000'
$env:AGRI_TEST_MINIO_BUCKET = 'agritraceability-stage6-test'
$env:AGRI_TEST_MINIO_ACCESS_KEY = '<local-test-access-key>'
$env:AGRI_TEST_MINIO_SECRET_KEY = '<local-test-secret-key>'
$env:AGRI_TEST_MINIO_USE_SSL = 'false'
dotnet test .\tests\AgriTraceability.IntegrationTests\AgriTraceability.IntegrationTests.csproj --filter FullyQualifiedName~MinioCheckpointIntegrationTests
```

MinIO server setup and bucket provisioning must use a test-only data directory, bucket, and credentials, independent from production and the SQL event database. The test service stores compact JSON objects at `checkpoints/{CheckpointId:N}.json` with `checkpointHash` and `chainSequence`; it writes and reads back the authoritative object before inserting the SQL mirror. Retrying with the same checkpoint ID reconciles a previously written object without overwriting different authoritative content. The MinIO tests are skipped when the dedicated test endpoint/credentials are not configured; run them against a real test server before accepting an environment.

Restore the local EF Core tool manifest and apply migrations from the `backend/` directory after setting the SQL Server environment variable:

```powershell
dotnet tool restore
dotnet ef database update --project .\src\AgriTraceability.Infrastructure\AgriTraceability.Infrastructure.csproj --startup-project .\src\AgriTraceability.API\AgriTraceability.API.csproj --context ApplicationDbContext
```

Create future migrations with `dotnet ef migrations add <MigrationName>` using the same `--project`, `--startup-project`, and `--context` options.

There is no public self-registration endpoint. Account creation is Administrator-only and organization-scoped; the first Administrator must be provisioned through a separately controlled deployment process. Permission policies require explicit `Permission` and `RolePermission` data; no default permission grants are seeded.

Configure `PublicTrace__BaseUrl` with the public frontend origin before creating batches or QR links; the API does not hard-code a public hostname. Batch creation stores the Batch, its `BATCH_CREATED` genesis event, AuditLog, and QR record in one SQL transaction. The QR URL uses `/trace/{opaque-code}`; the frontend route/public trace page is a separate frontend-stage deliverable.

The backend currently provides global catalog read/manage endpoints, organization-scoped batch list/detail/history queries, Batch creation with an atomic `BATCH_CREATED` genesis event, and QR creation/retrieval. Catalog and batch permissions must be provisioned explicitly (`catalog.category.read`, `catalog.category.manage`, `catalog.product.read`, `catalog.product.manage`, `batch.read`, `batch.create`, `batch.qr.manage`). Generic Event write endpoints remain disabled until their EventType/Payload schemas are approved. Production Hash/canonicalization and atomic append services are implemented; no unhashed official event append is accepted.
