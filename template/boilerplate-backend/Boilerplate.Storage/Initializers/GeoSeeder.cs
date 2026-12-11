using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Boilerplate.Middleware.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace Boilerplate.Storage.Initializers
{
    public partial class GeoSeeder
    {
        private const string DataResourcePrefix = "Boilerplate.Storage.Initializers.Data.Geo.";
        private const string CountryTable = "\"" + Areas.Geo + "\".\"Country\"";
        private const string StateTable = "\"" + Areas.Geo + "\".\"State\"";
        private const string CityTable = "\"" + Areas.Geo + "\".\"City\"";

        private readonly DateTime _now = DateTime.UtcNow;

        private readonly DatabaseContext _dbContext;
        private readonly ILogger<GeoSeeder> _logger;

        private int? _creatorUserId;

        public GeoSeeder(DatabaseContext dbContext, ILogger<GeoSeeder> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public void Seed()
        {
            if (_dbContext.Countries.Any())
            {
                return;
            }

            _creatorUserId = _dbContext.Users.Where(x => x.UserName == Entities.Users.AdminUserName).Select(x => (int?)x.Id).FirstOrDefault();
            var connection = (NpgsqlConnection)_dbContext.Database.GetDbConnection();

            Import(connection, "Countries.tsv", CountryTable + " (\"Id\", \"Code\", \"Name\"", (writer, values) =>
            {
                writer.Write(short.Parse(values[0], CultureInfo.InvariantCulture), NpgsqlDbType.Smallint);
                writer.Write(values[1], NpgsqlDbType.Varchar);
                writer.Write(values[2], NpgsqlDbType.Varchar);
            });
            Import(connection, "States.tsv", StateTable + " (\"Id\", \"CountryId\", \"Code\", \"Name\"", (writer, values) =>
            {
                writer.Write(int.Parse(values[0], CultureInfo.InvariantCulture), NpgsqlDbType.Integer);
                writer.Write(short.Parse(values[1], CultureInfo.InvariantCulture), NpgsqlDbType.Smallint);
                writer.Write(values[2], NpgsqlDbType.Varchar);
                writer.Write(values[3], NpgsqlDbType.Varchar);
            });
            Import(connection, "Cities.tsv", CityTable + " (\"Id\", \"CountryId\", \"StateId\", \"Name\"", (writer, values) =>
            {
                writer.Write(long.Parse(values[0], CultureInfo.InvariantCulture), NpgsqlDbType.Bigint);
                writer.Write(short.Parse(values[1], CultureInfo.InvariantCulture), NpgsqlDbType.Smallint);
                if (values[2].Length == 0)
                {
                    writer.WriteNull();
                }
                else
                {
                    writer.Write(int.Parse(values[2], CultureInfo.InvariantCulture), NpgsqlDbType.Integer);
                }

                writer.Write(values[3], NpgsqlDbType.Varchar);
            });

            _dbContext.Database.ExecuteSqlRaw("SELECT setval(pg_get_serial_sequence('" + CountryTable + "', 'Id'), (SELECT MAX(\"Id\") FROM " + CountryTable + "))");
            _dbContext.Database.ExecuteSqlRaw("SELECT setval(pg_get_serial_sequence('" + StateTable + "', 'Id'), (SELECT MAX(\"Id\") FROM " + StateTable + "))");
            _dbContext.Database.ExecuteSqlRaw("SELECT setval(pg_get_serial_sequence('" + CityTable + "', 'Id'), (SELECT MAX(\"Id\") FROM " + CityTable + "))");
        }

        private void Import(NpgsqlConnection connection, string fileName, string tableAndColumns, Action<NpgsqlBinaryImporter, string[]> writeValues)
        {
            using var importer = connection.BeginBinaryImport($"COPY {tableAndColumns}, \"IsDeleted\", \"CreatorUserId\", \"CreationTime\") FROM STDIN (FORMAT BINARY)");
            foreach (var values in ReadRows(fileName))
            {
                importer.StartRow();
                writeValues(importer, values);
                importer.Write(false, NpgsqlDbType.Boolean);
                if (_creatorUserId.HasValue)
                {
                    importer.Write(_creatorUserId.Value, NpgsqlDbType.Integer);
                }
                else
                {
                    importer.WriteNull();
                }

                importer.Write(_now, NpgsqlDbType.TimestampTz);
            }

            var rowCount = importer.Complete();
            LogTableSeeded(rowCount, tableAndColumns[..tableAndColumns.IndexOf(" (", StringComparison.Ordinal)]);
        }

        private static IEnumerable<string[]> ReadRows(string fileName)
        {
            using var stream = typeof(GeoSeeder).Assembly.GetManifestResourceStream(DataResourcePrefix + fileName) ?? throw new InvalidOperationException($"The embedded seed data {fileName} was not found.");
            using var reader = new StreamReader(stream);
            reader.ReadLine();
            while (reader.ReadLine() is { } line)
            {
                yield return line.Split('\t');
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "{RowCount} rows were seeded into {TableName}.")]
        private partial void LogTableSeeded(ulong rowCount, string tableName);
    }
}