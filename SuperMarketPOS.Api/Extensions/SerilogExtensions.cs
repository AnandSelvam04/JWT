using Serilog;
using Serilog.Events;
using Serilog.Sinks.PostgreSQL;
using NpgsqlTypes;

namespace SuperMarketPOS.Api.Extensions
{
    public static class SerilogExtensions
    {
        /// <summary>
        /// Configures Serilog to write logs to PostgreSQL database
        /// </summary>
        public static LoggerConfiguration AddPostgreSqlSink(
            this LoggerConfiguration loggerConfiguration,
            string connectionString,
            string tableName = "application_logs",
            LogEventLevel restrictedToMinimumLevel = LogEventLevel.Information)
        {
            var columnOptions = new Dictionary<string, ColumnWriterBase>
            {
                { "timestamp", new TimestampColumnWriter() },
                { "level", new LevelColumnWriter(true, NpgsqlDbType.Varchar) },
                { "message", new RenderedMessageColumnWriter(NpgsqlDbType.Text) },
                { "message_template", new MessageTemplateColumnWriter(NpgsqlDbType.Text) },
                { "exception", new ExceptionColumnWriter(NpgsqlDbType.Text) },
                { "properties", new LogEventSerializedColumnWriter(NpgsqlDbType.Jsonb) },
                { "log_event", new LogEventSerializedColumnWriter(NpgsqlDbType.Jsonb) }
            };

            return loggerConfiguration.WriteTo.PostgreSQL(
                connectionString: connectionString,
                tableName: tableName,
                columnOptions: columnOptions,
                restrictedToMinimumLevel: restrictedToMinimumLevel,
                needAutoCreateTable: true,
                schemaName: "public"
            );
        }
    }
}
