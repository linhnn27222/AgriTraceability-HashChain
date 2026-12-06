using System.Data.Common;
using System.Globalization;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AgriTraceability.Infrastructure.Integrity;

internal static class RecoveryMaintenanceLock
{
    private const string ResourceName = "AgriTraceability.HashChain.Maintenance";

    public static async Task AcquireSharedAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken) =>
        await AcquireAsync(context, "Shared", cancellationToken);

    public static async Task AcquireExclusiveAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken) =>
        await AcquireAsync(context, "Exclusive", cancellationToken);

    private static async Task AcquireAsync(
        ApplicationDbContext context,
        string lockMode,
        CancellationToken cancellationToken)
    {
        var command = context.Database.GetDbConnection().CreateCommand();
        await using (command)
        {
            command.CommandText = """
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock
                    @Resource = @resource,
                    @LockMode = @lockMode,
                    @LockOwner = N'Transaction',
                    @LockTimeout = 10000;
                SELECT @result;
                """;
            command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
            AddParameter(command, "@resource", ResourceName);
            AddParameter(command, "@lockMode", lockMode);

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (Convert.ToInt32(result, CultureInfo.InvariantCulture) < 0)
                throw new InvalidOperationException("Could not acquire the hash-chain recovery lock.");
        }
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
