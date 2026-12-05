using Microsoft.Extensions.Configuration;
using Npgsql;
using RepyPharma.Data;
using Xunit;

namespace RepyPharma.Consumption.Tests;

public class DatabaseConnectionStringTests
{
    private const string Local = "Host=127.0.0.1;Port=5432;Database=repypharm";
    private const string Aiven = "postgresql://fixture:fixture@pg.example.invalid:15432/defaultdb";

    [Theory]
    [InlineData("Development", "127.0.0.1", "repypharm", 5432)]
    [InlineData("Production", "pg.example.invalid", "defaultdb", 15432)]
    public void SelectsOnlyTheConnectionForTheEnvironment(string environment, string host, string database, int port)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:LocalConnection"] = Local,
            ["ConnectionStrings:DefaultConnection"] = "Host=legacy.invalid",
            ["AIVEN_DATABASE_URL"] = Aiven
        }).Build();

        var connection = new NpgsqlConnectionStringBuilder(DatabaseConnectionString.GetRequired(configuration, environment));
        Assert.Equal(host, connection.Host);
        Assert.Equal(database, connection.Database);
        Assert.Equal(port, connection.Port);
        if (environment == "Production")
            Assert.Equal(SslMode.Require, connection.SslMode);
    }

    [Theory]
    [InlineData("Development", "AIVEN_DATABASE_URL", Aiven)]
    [InlineData("Production", "ConnectionStrings:LocalConnection", Local)]
    public void MissingConfigurationDoesNotUseTheOtherDatabase(string environment, string otherKey, string otherConnection)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [otherKey] = otherConnection,
            ["ConnectionStrings:DefaultConnection"] = Local
        }).Build();

        Assert.Throws<InvalidOperationException>(() => DatabaseConnectionString.GetRequired(configuration, environment));
    }
}
