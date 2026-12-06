namespace AgriTraceability.IntegrationTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SqlServerTestCollection
{
    public const string Name = "SQL Server integration tests";
}
