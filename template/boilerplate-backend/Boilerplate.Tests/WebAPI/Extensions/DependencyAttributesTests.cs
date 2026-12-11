using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage;
using Boilerplate.Storage.Repositories;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Boilerplate.WebAPI.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.WebAPI.Extensions
{
    [TestClass]
    public sealed class DependencyAttributesTests
    {
        private DatabaseContext _context;
        private ServiceCollection _services;

        [TestInitialize]
        public void Initialize()
        {
            var session = MockAppSession.Create();
            _context = MockDatabase.CreateInMemory(new MockDataSet(), session);
            _services = new ServiceCollection();
            _services.AddSingleton(_context);
            _services.AddSingleton<IMapper>(MockMapper.Create(session));
            _services.RegisterServicesWithAttributes(typeof(Repository<,>).Assembly);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context.Dispose();
        }

        [TestMethod]
        public void AGenericServiceIsRegisteredOnlyWithItsOpenGenericInterface()
        {
            var descriptor = _services.Single(x => x.ImplementationType == typeof(Repository<,>));
            var filteredDescriptor = _services.Single(x => x.ImplementationType == typeof(Repository<,,>));

            Assert.AreEqual(typeof(IRepository<,>), descriptor.ServiceType);
            Assert.AreEqual(ServiceLifetime.Scoped, descriptor.Lifetime);
            Assert.AreEqual(typeof(IRepository<,,>), filteredDescriptor.ServiceType);
            Assert.AreEqual(ServiceLifetime.Scoped, filteredDescriptor.Lifetime);
        }

        [TestMethod]
        public void AnEntityWithItsOwnRepositoryIsResolvedWithIt()
        {
            using var provider = _services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<IRepository<short, Role>>();

            Assert.IsInstanceOfType<RoleRepository>(repository);
        }

        [TestMethod]
        public async Task AnEntityWithoutItsOwnRepositoryIsResolvedWithTheGenericRepository()
        {
            _services.Remove(_services.Single(x => x.ServiceType == typeof(IRepository<short, Role>)));
            using var provider = _services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<IRepository<short, Role>>();

            Assert.AreEqual(typeof(Repository<short, Role>), repository.GetType());
            var count = await repository.GetTableAsQueryable().CountAsync();
            Assert.AreEqual(MockRoles.All().Count(x => !x.IsDeleted), count);
        }

        [TestMethod]
        public async Task AnEntityWithoutItsOwnFilteredRepositoryIsResolvedWithTheGenericFilteredRepository()
        {
            _services.Remove(_services.Single(x => x.ServiceType == typeof(IRepository<short, Role, RoleFilterDto>)));
            using var provider = _services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<IRepository<short, Role, RoleFilterDto>>();
            var roles = await repository.GetListAsync(new RoleFilterDto { IsAllData = true });

            Assert.AreEqual(typeof(Repository<short, Role, RoleFilterDto>), repository.GetType());
            Assert.AreEqual(MockRoles.All().Count(x => !x.IsDeleted), roles.Count);
        }
    }
}