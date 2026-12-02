using Codeer.LowCode.Blazor;
using Codeer.LowCode.Blazor.DataIO.Connectors;
using Codeer.LowCode.Blazor.DataIO.Db;
using Codeer.LowCode.Blazor.DataIO.Db.Definition;
using Codeer.LowCode.Blazor.DbAccess;
using Codeer.LowCode.Blazor.SystemSettings;

namespace Test.DBLogic
{
    /// <summary>
    /// コネクター (SQL のデータソースではないデータソース) を渡した DbAccessor。
    /// コネクターのデータソースは SQL のデータソースとして扱わない (GetDataSource は null・SQL は例外)。ほかのデータソースは今までどおり。
    /// </summary>
    public class ConnectorTest
    {
        sealed class StubConnector : IDataSourceConnector
        {
            public StubConnector(string dataSourceName) => DataSourceName = dataSourceName;
            public string DataSourceName { get; }
            public Task<List<DbTableDefinition>> GetTableDefinitionsAsync() => throw new NotSupportedException();
            public Task<DbTableDefinition?> GetTableDefinitionAsync(string tableName) => throw new NotSupportedException();
            public Task<ConnectorSelectResult> SelectAsync(ConnectorSelectQuery query) => throw new NotSupportedException();
            public Task<ConnectorAggregateResult> AggregateAsync(ConnectorAggregateQuery query) => throw new NotSupportedException();
            public Task<ConnectorInsertResult> InsertAsync(ConnectorInsertCommand command) => throw new NotSupportedException();
            public Task<ConnectorUpdateResult> UpdateAsync(ConnectorUpdateCommand command) => throw new NotSupportedException();
            public Task<ConnectorDeleteResult> DeleteAsync(ConnectorDeleteCommand command) => throw new NotSupportedException();
        }

        static DataSource[] DataSources() =>
        [
            new DataSource { Name = "Main", DataSourceType = DataSourceType.SQLite, ConnectionString = "Data Source=:memory:" },
            new DataSource { Name = "Saas", DataSourceType = DataSourceType.Connector, ConnectionString = "x" },
        ];

        [Test]
        public async Task コネクターのデータソースはコネクターを返しSQLのデータソースとしては返さない()
        {
            var connector = new StubConnector("Saas");
            await using var db = new DbAccessor(DataSources()) { Connectors = [connector] };
            IDbAccessor accessor = db;

            accessor.GetConnector("Saas").IsSameReferenceAs(connector);
            accessor.GetConnector("Main").IsNull();
            accessor.GetDataSource("Saas").IsNull();
            accessor.GetDataSource("Main")!.DataSourceType.Is(DataSourceType.SQLite);
            accessor.GetTransaction("Saas").IsNull();
        }

        [Test]
        public async Task コネクターのデータソースへのSQLは例外でほかのデータソースは今までどおり()
        {
            await using var db = new DbAccessor(DataSources()) { Connectors = [new StubConnector("Saas")] };

            Assert.ThrowsAsync<LowCodeException>(() => db.QueryAsync("Saas", "select 1", new()));
            Assert.ThrowsAsync<LowCodeException>(() => db.ExecuteAsync("Saas", "select 1", new()));
            Assert.Throws<LowCodeException>(() => db.GetConnection("Saas"));

            (await db.QueryAsync("Main", "select 1 as v", new())).Count.Is(1);
        }

        [Test]
        public async Task コネクターを渡さなければ今までどおり()
        {
            await using var db = new DbAccessor(DataSources());
            IDbAccessor accessor = db;

            accessor.GetConnector("Saas").IsNull();
            accessor.GetDataSource("Saas")!.DataSourceType.Is(DataSourceType.Connector);
        }

        [Test]
        public void 同じデータソース名のコネクターが2つなら例外()
            => Assert.Throws<LowCodeException>(() => new DbAccessor(DataSources()) { Connectors = [new StubConnector("Saas"), new StubConnector("Saas")] });
    }
}
