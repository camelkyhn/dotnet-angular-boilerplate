using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Hubs;
using Boilerplate.Business.Services.System;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Boilerplate.Tests.Business.Services.System
{
    [TestClass]
    public sealed class RealtimeNotifierServiceTests
    {
        private const string GroupName = "Entity:Role";
        private const string MethodName = "EntityChange:Role";

        private IHubContext<NotificationHub> _hubContext;
        private IClientProxy _allClients;
        private IClientProxy _groupClients;
        private MockLogger<RealtimeNotifierService> _logger;
        private RealtimeNotifierService _service;

        [TestInitialize]
        public void Initialize()
        {
            _hubContext = Substitute.For<IHubContext<NotificationHub>>();
            _allClients = Substitute.For<IClientProxy>();
            _groupClients = Substitute.For<IClientProxy>();
            _hubContext.Clients.All.Returns(_allClients);
            _hubContext.Clients.Group(GroupName).Returns(_groupClients);
            _logger = new MockLogger<RealtimeNotifierService>();
            _service = new RealtimeNotifierService(_hubContext, _logger);
        }

        [TestMethod]
        public async Task SendAsyncSendsTheDataToAllClients()
        {
            var data = new { Id = 1 };

            await _service.SendAsync(MethodName, data);

            await _allClients.Received(1).SendCoreAsync(MethodName, Arg.Is<object[]>(x => x.Length == 1 && x[0] == (object)data), Arg.Any<CancellationToken>());
            await _groupClients.DidNotReceiveWithAnyArgs().SendCoreAsync(null, null, CancellationToken.None);
        }

        [TestMethod]
        public async Task SendAsyncSendsTheDataToTheGroup()
        {
            var data = new { Id = 2 };

            await _service.SendAsync(GroupName, MethodName, data);

            await _groupClients.Received(1).SendCoreAsync(MethodName, Arg.Is<object[]>(x => x.Length == 1 && x[0] == (object)data), Arg.Any<CancellationToken>());
            await _allClients.DidNotReceiveWithAnyArgs().SendCoreAsync(null, null, CancellationToken.None);
        }

        [TestMethod]
        public async Task SendAsyncLogsAFailureInsteadOfThrowing()
        {
            _allClients.SendCoreAsync(Arg.Any<string>(), Arg.Any<object[]>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("Backplane is down."));

            await _service.SendAsync(MethodName, 3);

            var entry = _logger.Entries.Single();
            Assert.AreEqual(LogLevel.Error, entry.Level);
            StringAssert.Contains(entry.Message, $"Method: '{MethodName}'");
            StringAssert.Contains(entry.Message, "Data: 3");
            Assert.AreEqual("Backplane is down.", entry.Exception.Message);
        }

        [TestMethod]
        public async Task SendAsyncToAGroupLogsAFailureInsteadOfThrowing()
        {
            _groupClients.SendCoreAsync(Arg.Any<string>(), Arg.Any<object[]>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());

            await _service.SendAsync(GroupName, MethodName, 4);

            var entry = _logger.Entries.Single();
            Assert.AreEqual(LogLevel.Error, entry.Level);
            StringAssert.Contains(entry.Message, $"Group: '{GroupName}'");
            StringAssert.Contains(entry.Message, $"Method: '{MethodName}'");
        }

        [TestMethod]
        public async Task SendAsyncLogsNothingWhenItSucceeds()
        {
            await _service.SendAsync(GroupName, MethodName, 5);

            Assert.IsEmpty(_logger.Entries);
        }

        [TestMethod]
        public async Task SendToUserAsyncSendsTheDataToTheUser()
        {
            var userClients = Substitute.For<IClientProxy>();
            _hubContext.Clients.User("7").Returns(userClients);
            var data = new { Id = 6 };

            await _service.SendToUserAsync(7, MethodName, data);

            await userClients.Received(1).SendCoreAsync(MethodName, Arg.Is<object[]>(x => x.Length == 1 && x[0] == (object)data), Arg.Any<CancellationToken>());
            await _allClients.DidNotReceiveWithAnyArgs().SendCoreAsync(null, null, CancellationToken.None);
        }

        [TestMethod]
        public async Task SendToUserAsyncLogsAFailureInsteadOfThrowing()
        {
            var userClients = Substitute.For<IClientProxy>();
            userClients.SendCoreAsync(Arg.Any<string>(), Arg.Any<object[]>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException());
            _hubContext.Clients.User("7").Returns(userClients);

            await _service.SendToUserAsync(7, MethodName, 8);

            var entry = _logger.Entries.Single();
            Assert.AreEqual(LogLevel.Error, entry.Level);
            StringAssert.Contains(entry.Message, "User: 7");
            StringAssert.Contains(entry.Message, $"Method: '{MethodName}'");
        }

        [TestMethod]
        public async Task SendToUsersAsyncSendsTheDataOnceToEveryDistinctUserInChunks()
        {
            var sentUserIdLists = new List<string[]>();
            var usersClients = Substitute.For<IClientProxy>();
            _hubContext.Clients.Users(Arg.Do<IReadOnlyList<string>>(x => sentUserIdLists.Add(x.ToArray()))).Returns(usersClients);
            var userIdList = Enumerable.Range(1, 2500).Append(1).Append(2500).ToList();

            await _service.SendToUsersAsync(userIdList, MethodName, 9);

            CollectionAssert.AreEqual(new List<int> { 1000, 1000, 500 }, sentUserIdLists.Select(x => x.Length).ToList());
            CollectionAssert.AreEqual(Enumerable.Range(1, 2500).Select(x => x.ToString(CultureInfo.InvariantCulture)).ToList(), sentUserIdLists.SelectMany(x => x).ToList());
            await usersClients.Received(3).SendCoreAsync(MethodName, Arg.Is<object[]>(x => x.Length == 1 && (int)x[0] == 9), Arg.Any<CancellationToken>());
            Assert.IsEmpty(_logger.Entries);
        }

        [TestMethod]
        public async Task SendToUsersAsyncLogsAFailedChunkAndStillSendsTheOthers()
        {
            var usersClients = Substitute.For<IClientProxy>();
            usersClients.SendCoreAsync(Arg.Any<string>(), Arg.Any<object[]>(), Arg.Any<CancellationToken>()).Returns(_ => throw new InvalidOperationException(), _ => Task.CompletedTask);
            _hubContext.Clients.Users(Arg.Any<IReadOnlyList<string>>()).Returns(usersClients);

            await _service.SendToUsersAsync(Enumerable.Range(1, 1200).ToList(), MethodName, 10);

            await usersClients.Received(2).SendCoreAsync(MethodName, Arg.Any<object[]>(), Arg.Any<CancellationToken>());
            var entry = _logger.Entries.Single();
            Assert.AreEqual(LogLevel.Error, entry.Level);
            StringAssert.Contains(entry.Message, "Users: 1000");
            StringAssert.Contains(entry.Message, $"Method: '{MethodName}'");
        }

        [TestMethod]
        public async Task SendToUsersAsyncSendsNothingForAnEmptyList()
        {
            await _service.SendToUsersAsync([], MethodName, 11);

            _hubContext.Clients.DidNotReceiveWithAnyArgs().Users(default(IReadOnlyList<string>));
        }
    }
}
