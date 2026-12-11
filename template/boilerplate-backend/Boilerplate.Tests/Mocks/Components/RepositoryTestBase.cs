using System.Threading.Tasks;
using Boilerplate.Middleware.Web;
using Boilerplate.Storage;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Mocks.Components
{
    public abstract class InMemoryRepositoryTestBase
    {
        protected MockDataSet Data { get; private set; }
        protected AppSession Session { get; private set; }
        protected DatabaseContext Context { get; private set; }

        [TestInitialize]
        public void InitializeDatabase()
        {
            Data = new MockDataSet();
            Session = MockAppSession.Create();
            Context = MockDatabase.CreateInMemory(Data, Session);
        }

        [TestCleanup]
        public void CleanupDatabase()
        {
            Context.Dispose();
        }
    }

    public abstract class PostgreSqlRepositoryTestBase
    {
        protected MockDataSet Data { get; private set; }
        protected AppSession Session { get; private set; }
        protected DatabaseContext Context { get; private set; }

        [TestInitialize]
        public async Task InitializeDatabaseAsync()
        {
            Data = new MockDataSet();
            Session = MockAppSession.Create();
            Context = await MockDatabase.CreatePostgreSqlAsync(Data, Session);
        }

        [TestCleanup]
        public async Task CleanupDatabaseAsync()
        {
            await Context.Database.EnsureDeletedAsync();
            await Context.DisposeAsync();
        }
    }
}
