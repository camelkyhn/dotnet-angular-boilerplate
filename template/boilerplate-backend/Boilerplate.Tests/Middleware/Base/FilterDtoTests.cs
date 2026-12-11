using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Middleware.Base
{
    [TestClass]
    public sealed class FilterDtoTests
    {
        [TestMethod]
        [DataRow(0, PageSizes.Default)]
        [DataRow(-3, PageSizes.Default)]
        [DataRow(25, 25)]
        [DataRow(PageSizes.Maximum, PageSizes.Maximum)]
        [DataRow(PageSizes.Maximum + 1, PageSizes.Maximum)]
        [DataRow(int.MaxValue, PageSizes.Maximum)]
        public void ThePageSizeStaysBetweenOneAndTheMaximum(int pageSize, int expected)
        {
            Assert.AreEqual(expected, new FilterDto { PageSize = pageSize }.PageSize);
        }

        [TestMethod]
        [DataRow(0, 1)]
        [DataRow(-1, 1)]
        [DataRow(7, 7)]
        public void ThePageNumberStartsAtOne(int pageNumber, int expected)
        {
            Assert.AreEqual(expected, new FilterDto { PageNumber = pageNumber }.PageNumber);
        }
    }
}