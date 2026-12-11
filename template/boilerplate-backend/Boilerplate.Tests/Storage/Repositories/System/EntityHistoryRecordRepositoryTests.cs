using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.System
{
    [TestClass]
    public sealed class EntityHistoryRecordRepositoryTests : InMemoryRepositoryTestBase
    {
        private EntityHistoryRecordRepository _repository;

        [TestInitialize]
        public void InitializeRepository()
        {
            _repository = new EntityHistoryRecordRepository(Context, MockMapper.Create(Session));
            Context.EntityHistoryRecords.AddRange(
                new EntityHistoryRecord { Id = 1, EntityName = "User", EntityId = "2", DateTime = new DateTime(2026, 11, 8), EntityPropertyChangeDictionary = "{}" },
                new EntityHistoryRecord { Id = 2, EntityName = "User", EntityId = "2", DateTime = new DateTime(2026, 11, 10), EntityPropertyChangeDictionary = "{}", UserId = MockUsers.AdminId },
                new EntityHistoryRecord { Id = 3, EntityName = "User", EntityId = "2", DateTime = new DateTime(2026, 11, 9), EntityPropertyChangeDictionary = "{}" },
                new EntityHistoryRecord { Id = 4, EntityName = "User", EntityId = "20", DateTime = new DateTime(2026, 11, 11), EntityPropertyChangeDictionary = "{}" },
                new EntityHistoryRecord { Id = 5, EntityName = "Role", EntityId = "2", DateTime = new DateTime(2026, 11, 12), EntityPropertyChangeDictionary = "{}" });
            Context.SaveChanges();
        }

        [TestMethod]
        public async Task GetListByEntityAsyncReturnsEveryRecordOfTheEntityOldestFirst()
        {
            var records = await _repository.GetListByEntityAsync("User", "2");

            CollectionAssert.AreEqual(new List<long> { 1, 3, 2 }, records.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncFiltersTheExactEntityAndSortsNewestFirst()
        {
            var filter = new EntityHistoryRecordFilterDto { EntityName = "User", EntityId = "2", IsAllData = true };

            var records = await _repository.GetListAsync(filter);

            CollectionAssert.AreEqual(new List<long> { 2, 3, 1 }, records.Select(x => x.Id).ToList());
            Assert.AreEqual("DateTime desc", filter.SortBy);
            Assert.AreEqual(3, filter.TotalCount);
        }

        [TestMethod]
        public async Task GetListAsyncHonorsTheRequestedSortAndPage()
        {
            var filter = new EntityHistoryRecordFilterDto { EntityName = "User", EntityId = "2", SortBy = "DateTime asc", PageSize = 2, PageNumber = 2 };

            var records = await _repository.GetListAsync(filter);

            Assert.AreEqual(2, records.Single().Id);
            Assert.AreEqual(3, filter.TotalCount);
        }
    }
}