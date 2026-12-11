using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class PaginationPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private const string EntityName = "Paged";
        private const int RecordCount = PageSizes.MaximumAllData + 5;

        private EntityHistoryRecordRepository _repository;

        [TestInitialize]
        public async Task InitializeRecordsAsync()
        {
            _repository = new EntityHistoryRecordRepository(Context, MockMapper.Create(Session));
            Context.EntityHistoryRecords.AddRange(Enumerable.Range(1, RecordCount).Select(index => new EntityHistoryRecord
            {
                EntityName = EntityName,
                EntityId = "1",
                DateTime = MockClock.DaysAgo(1).AddSeconds(index),
                EntityPropertyChangeDictionary = "{}"
            }));
            await Context.SaveChangesAsync();
        }

        [TestMethod]
        public async Task AllDataReturnsAtMostTheLimitButCountsEveryRecord()
        {
            var filter = Filter();
            filter.IsAllData = true;

            var records = await _repository.GetListAsync(filter);

            Assert.HasCount(PageSizes.MaximumAllData, records);
            Assert.AreEqual(RecordCount, filter.TotalCount);
        }

        [TestMethod]
        public async Task AllDataIsPagedByTheLimit()
        {
            var filter = Filter();
            filter.IsAllData = true;
            filter.PageNumber = 2;
            filter.SortBy = nameof(EntityHistoryRecord.DateTime);

            var records = await _repository.GetListAsync(filter);

            Assert.HasCount(RecordCount - PageSizes.MaximumAllData, records);
            Assert.AreEqual(PageSizes.MaximumAllData, filter.PageSize);
            Assert.AreEqual(MockClock.DaysAgo(1).AddSeconds(PageSizes.MaximumAllData + 1), records[0].DateTime);
        }

        [TestMethod]
        public async Task APageIsNeverLargerThanTheMaximumPageSize()
        {
            var filter = Filter();
            filter.PageSize = 500;

            var records = await _repository.GetListAsync(filter);

            Assert.AreEqual(PageSizes.Maximum, filter.PageSize);
            Assert.HasCount(PageSizes.Maximum, records);
        }

        [TestMethod]
        public async Task APageBeyondTheLargestOffsetIsEmpty()
        {
            var filter = Filter();
            filter.PageSize = PageSizes.Maximum;
            filter.PageNumber = int.MaxValue;

            var result = await _repository.GetListAsync(filter);
            Assert.IsEmpty(result);
            Assert.AreEqual(RecordCount, filter.TotalCount);
        }

        private static EntityHistoryRecordFilterDto Filter()
        {
            return new EntityHistoryRecordFilterDto { EntityName = EntityName, EntityId = "1" };
        }
    }
}