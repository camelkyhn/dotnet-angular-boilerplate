using System.Threading.Tasks;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Boilerplate.Tests
{
    [TestClass]
    public static class AssemblySetup
    {
        public const string PostgreSqlCategory = "PostgreSql";

        [AssemblyCleanup]
        public static async Task CleanupAsync()
        {
            await MockDatabase.StopPostgreSqlAsync();
        }
    }
}
