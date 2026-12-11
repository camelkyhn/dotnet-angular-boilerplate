using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Dtos.Identity.UserLoginAttempts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.FilterDtos.Identity;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class LoginHistoryServiceTests
    {
        private ServiceMocks _mocks;
        private LoginHistoryService _service;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateLoginHistoryService();
            _mocks.Session.UserId = MockUsers.MemberId;
        }

        [TestMethod]
        public async Task GetListAsyncReturnsOnlyThePageOfTheCurrentUser()
        {
            var filterDto = new UserLoginAttemptFilterDto { UserId = MockUsers.AdminId, PageNumber = 2, PageSize = 10 };
            var attempts = new List<UserLoginAttemptDto> { new() { Id = 11 } };
            _mocks.UserLoginAttemptRepository.GetListAsSelectedAsync(filterDto, Arg.Any<Expression<Func<UserLoginAttempt, UserLoginAttemptDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    call.Arg<UserLoginAttemptFilterDto>().TotalCount = 11;
                    return attempts;
                });

            var result = await _service.GetListAsync(filterDto);

            Assert.AreEqual(MockUsers.MemberId, filterDto.UserId);
            Assert.AreSame(attempts, result.Items);
            Assert.AreEqual(11, result.Pagination.TotalCount);
            Assert.AreEqual(2, result.Pagination.PageNumber);
            Assert.AreEqual(10, result.Pagination.PageSize);
        }
    }
}