using System;
using System.IO;
#if GEO
using System.Linq.Expressions;
#endif
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.System;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Addresses;
#endif
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Dtos.System.Realtime;
#if GEO
using Boilerplate.Middleware.Entities.Geo;
#endif
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SkiaSharp;

namespace Boilerplate.Tests.Business.Services.Identity
{
    [TestClass]
    public sealed class ProfileServiceTests
    {
#if GEO
        private const int AddressId = 40;
        private const long CityId = 133465;
#endif
        private static readonly Guid OldImageId = Guid.Parse("01968a5c-0000-7000-8000-000000000001");

        private ServiceMocks _mocks;
        private ProfileService _service;
        private User _user;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _mocks.Session.UserId = MockUsers.MemberId;
            _service = _mocks.CreateProfileService();
#if GEO
            var country = new Country { Id = 226, Name = "Turkey", Code = "TR" };
            var state = new State { Id = 3480, Name = "Istanbul", CountryId = country.Id, Country = country };
            var city = new City { Id = CityId, Name = "Arnavutkoy", StateId = state.Id, State = state, CountryId = country.Id, Country = country };
#endif
            _user = new User
            {
                Id = MockUsers.MemberId,
                FirstName = "Mira",
                LastName = "Member",
                UserName = "mira",
                Email = "mira@boilerplate.test",
#if GEO
                AddressId = AddressId,
                Address = new Address { Id = AddressId, FirstLine = "Hero Street 1", PostalCode = "34275", CityId = CityId, City = city, CreatorUserId = MockUsers.MemberId, CreatorUser = new User { Id = MockUsers.MemberId, FirstName = "Mira", LastName = "Member" } },
#endif
                ImageFileRecordId = OldImageId
            };
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(_user);
#if GEO
            _mocks.CityRepository.FirstOrDefaultAsync(Arg.Any<Expression<Func<City, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(call => MockProjections.FirstMatch(new[] { city })(call));
            _mocks.AddressRepository.GetAsSelectedAsync(AddressId, Arg.Any<Expression<Func<Address, GetAddressForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call => MockProjections.Project<Address, GetAddressForViewDto>(_user.Address)(call));
            _mocks.AddressRepository.UpdateAsync(Arg.Any<CreateOrUpdateAddressDto>(), Arg.Any<CancellationToken>())
                .Returns(call => new Address { Id = call.Arg<CreateOrUpdateAddressDto>().Id.GetValueOrDefault(), CityId = call.Arg<CreateOrUpdateAddressDto>().CityId.GetValueOrDefault() });
            _mocks.AddressRepository.CreateAsync(Arg.Any<CreateOrUpdateAddressDto>(), Arg.Any<CancellationToken>())
                .Returns(call => new Address { Id = 41, CityId = call.Arg<CreateOrUpdateAddressDto>().CityId.GetValueOrDefault() });
            _mocks.AddressRepository.DeleteAsync(AddressId, Arg.Any<CancellationToken>()).Returns(true);
#endif
        }

        [TestMethod]
#if GEO
        public async Task GetAsyncReturnsTheNameImageAndAddressOfTheCurrentUser()
#else
        public async Task GetAsyncReturnsTheNameAndImageOfTheCurrentUser()
#endif
        {
            var result = await _service.GetAsync();

            Assert.AreEqual("Mira Member", result.FullName);
            Assert.AreEqual("mira@boilerplate.test", result.Email);
            Assert.AreEqual(OldImageId, result.ImageFileRecordId);
#if GEO
            Assert.AreEqual("Hero Street 1", result.Address.Address.FirstLine);
            Assert.AreEqual(CityId, result.Address.Address.CityId);
            Assert.AreEqual("Arnavutkoy", result.Address.CityName);
            Assert.AreEqual(3480, result.Address.StateId);
            Assert.AreEqual("Istanbul", result.Address.StateName);
            Assert.AreEqual((short)226, result.Address.CountryId);
            Assert.AreEqual("Turkey", result.Address.CountryName);
#endif
        }

#if GEO
        [TestMethod]
        public async Task GetAsyncReturnsNoAddressForAUserWithoutOne()
        {
            _user.AddressId = null;
            _user.Address = null;

            var result = await _service.GetAsync();

            Assert.IsNull(result.Address);
        }

#endif
        [TestMethod]
        public async Task GetAsyncFailsForAMissingUser()
        {
            _mocks.Session.UserId = MockUsers.MissingId;

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync());
        }

#if GEO
        [TestMethod]
        public async Task UpdateAsyncSavesTheTrimmedNameAndTheAddressAndNotifiesTheUserGroup()
        {
            var dto = new UpdateProfileDto
            {
                FirstName = " Mirabel ",
                LastName = " Hero ",
                Address = new CreateOrUpdateAddressDto { FirstLine = " Hero Street 2 ", SecondLine = " ", PostalCode = " 34277 ", CityId = CityId }
            };

            await _service.UpdateAsync(dto);

            Assert.AreEqual("Mirabel", _user.FirstName);
            Assert.AreEqual("Hero", _user.LastName);
            await _mocks.AddressRepository.Received(1).UpdateAsync(Arg.Is<CreateOrUpdateAddressDto>(x => x.Id == AddressId && x.FirstLine == "Hero Street 2" && x.SecondLine == null && x.PostalCode == "34277"), Arg.Any<CancellationToken>());
            await _mocks.AddressRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(CreateOrUpdateAddressDto));
            await _mocks.UserRepository.Received(1).UpdateAsync(_user, Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertUserChangeSentAsync();
        }
#else
        [TestMethod]
        public async Task UpdateAsyncSavesTheTrimmedNameAndNotifiesTheUserGroup()
        {
            await _service.UpdateAsync(new UpdateProfileDto { FirstName = " Mirabel ", LastName = " Hero " });

            Assert.AreEqual("Mirabel", _user.FirstName);
            Assert.AreEqual("Hero", _user.LastName);
            await _mocks.UserRepository.Received(1).UpdateAsync(_user, Arg.Any<CancellationToken>());
            await AssertUserChangeSentAsync();
        }
#endif

#if GEO
        [TestMethod]
        public async Task UpdateAsyncNotifiesTheUserGroupEvenWhenTheRequestIsCancelledAfterTheCommit()
        {
            using var cancellationTokenSource = new CancellationTokenSource();
            _mocks.Transaction.CommitAsync(Arg.Any<CancellationToken>()).Returns(_ => cancellationTokenSource.CancelAsync());
            _mocks.UserRepository.GetAsync(MockUsers.MemberId, Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<CancellationToken>().IsCancellationRequested ? throw new OperationCanceledException() : _user);

            await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => _service.UpdateAsync(new UpdateProfileDto { FirstName = "Mirabel", LastName = "Member" }, cancellationTokenSource.Token));
            await AssertUserChangeSentAsync();
        }

        [TestMethod]
        public async Task UpdateAsyncCreatesTheFirstAddressOfTheUser()
        {
            _user.AddressId = null;

            await _service.UpdateAsync(new UpdateProfileDto
            {
                FirstName = "Mira",
                LastName = "Member",
                Address = new CreateOrUpdateAddressDto { FirstLine = "Hero Street 3", CityId = CityId }
            });

            Assert.AreEqual(41, _user.AddressId);
            await _mocks.AddressRepository.Received(1).CreateAsync(Arg.Is<CreateOrUpdateAddressDto>(x => x.Id == null && x.FirstLine == "Hero Street 3" && x.CityId == CityId && x.PostalCode == null), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task UpdateAsyncDeletesTheAddressWhenItIsLeftEmpty()
        {
            await _service.UpdateAsync(new UpdateProfileDto { FirstName = "Mira", LastName = "Member" });

            Assert.IsNull(_user.AddressId);
            await _mocks.AddressRepository.Received(1).DeleteAsync(AddressId, Arg.Any<CancellationToken>());
            await _mocks.UserRepository.Received(1).UpdateAsync(_user, Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task UpdateAsyncFailsForACityWhichDoesNotExist()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.UpdateAsync(new UpdateProfileDto
            {
                FirstName = "Mira",
                LastName = "Member",
                Address = new CreateOrUpdateAddressDto { FirstLine = "Nowhere 1", CityId = 1 }
            }));

            CollectionAssert.AreEqual(new[] { Errors.InvalidCity }, exception.FieldErrors[$"{nameof(UpdateProfileDto.Address)}.{nameof(CreateOrUpdateAddressDto.CityId)}"]);
            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(User));
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await AssertNoUserChangeSentAsync();
        }

        [TestMethod]
        public async Task UpdateAsyncFailsWithoutCommittingWhenTheAddressCanNotBeSaved()
        {
            _mocks.AddressRepository.UpdateAsync(Arg.Any<CreateOrUpdateAddressDto>(), Arg.Any<CancellationToken>()).Returns((Address)null);

            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.UpdateAsync(new UpdateProfileDto
            {
                FirstName = "Mirabel",
                LastName = "Member",
                Address = new CreateOrUpdateAddressDto { FirstLine = "Hero Street 2", CityId = CityId }
            }));
            Assert.AreEqual("Mira", _user.FirstName);
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync(CancellationToken.None);
            await AssertNoUserChangeSentAsync();
        }

#endif
        [TestMethod]
        public async Task UpdateImageAsyncStoresTheProcessedImageAndDeletesTheOldOne()
        {
            _mocks.FileRecordRepository.CreateAsync(Arg.Any<FileRecord>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<FileRecord>());

            await _service.UpdateUserImageAsync(CreateImageDto("mira.png", MockImages.Create(400, 200, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue), 200, 0, 200));

            var imageId = _user.ImageFileRecordId!.Value;
            var content = _mocks.FileStore.Files[imageId];
            Assert.AreEqual(ImageProcessingHelper.OutputSize, MockImages.Describe(content).Width);
            await _mocks.FileRecordRepository.Received(1).CreateAsync(Arg.Is<FileRecord>(x =>
                x.Id == imageId && x.Name == "mira.webp" && x.OriginalName == "mira.png" && x.ContentType == ImageProcessingHelper.OutputContentType && x.ContentLength == content.Length), Arg.Any<CancellationToken>());
            await _mocks.FileRecordRepository.Received(1).DeleteAsync(OldImageId, Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertUserChangeSentAsync();
        }

        [TestMethod]
        public async Task UpdateImageAsyncKeepsALongFileNameInsideTheColumnLengths()
        {
            _mocks.FileRecordRepository.CreateAsync(Arg.Any<FileRecord>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<FileRecord>());
            var fileName = new string('a', 300) + ".png";

            await _service.UpdateUserImageAsync(CreateImageDto(fileName, MockImages.Create(20, 20, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue), 0, 0, 20));

            await _mocks.FileRecordRepository.Received(1).CreateAsync(Arg.Is<FileRecord>(x => x.Name.Length == MaxLengths.MediumText && x.Name.EndsWith(".webp") && x.OriginalName.Length == MaxLengths.LargeText), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task UpdateImageAsyncDeletesTheStoredFileWhenTheRecordIsNotSaved()
        {
            _mocks.FileRecordRepository.CreateAsync(Arg.Any<FileRecord>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("The database is unavailable."));

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.UpdateUserImageAsync(CreateImageDto("mira.png", MockImages.Create(20, 20, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue), 0, 0, 20)));

            Assert.IsEmpty(_mocks.FileStore.Files);
            await _mocks.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task UpdateImageAsyncFailsForATooLargeFile()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.UpdateUserImageAsync(CreateImageDto("large.png", new byte[Boilerplate.Business.Constants.FileRecords.MaximumImageLength + 1], 0, 0, 1)));

            CollectionAssert.AreEqual(new[] { Errors.ImageTooLarge }, exception.FieldErrors[nameof(UpdateUserImageDto.File)]);
            await AssertImageNotChangedAsync();
        }

        [TestMethod]
        public async Task UpdateImageAsyncFailsForAFileWhichIsNotAnImage()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.UpdateUserImageAsync(CreateImageDto("mira.png", "not an image"u8.ToArray(), 0, 0, 1)));

            CollectionAssert.AreEqual(new[] { Errors.InvalidImage }, exception.FieldErrors[nameof(UpdateUserImageDto.File)]);
            await AssertImageNotChangedAsync();
        }

        [TestMethod]
        public async Task UpdateImageAsyncFailsForAnAreaOutsideTheImage()
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.UpdateUserImageAsync(CreateImageDto("mira.png", MockImages.Create(20, 20, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue), 10, 10, 20)));

            CollectionAssert.AreEqual(new[] { Errors.InvalidCropArea }, exception.FieldErrors[nameof(UpdateUserImageDto.Size)]);
            await AssertImageNotChangedAsync();
        }

        [TestMethod]
        public async Task DeleteImageAsyncRemovesTheImageAndNotifiesTheUserGroup()
        {
            var result = await _service.DeleteUserImageAsync();

            Assert.IsNull(_user.ImageFileRecordId);
            Assert.IsNull(result.ImageFileRecordId);
            await _mocks.FileRecordRepository.Received(1).DeleteAsync(OldImageId, Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await AssertUserChangeSentAsync();
        }

        [TestMethod]
        public async Task DeleteImageAsyncDoesNothingForAUserWithoutAnImage()
        {
            _user.ImageFileRecordId = null;

            await _service.DeleteUserImageAsync();

            await _mocks.UserRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(User));
            await AssertNoUserChangeSentAsync();
        }

        private static UpdateUserImageDto CreateImageDto(string fileName, byte[] content, int x, int y, int size)
        {
            return new UpdateUserImageDto
            {
                File = new FormFile(new MemoryStream(content), 0, content.Length, nameof(UpdateUserImageDto.File), fileName),
                X = x,
                Y = y,
                Size = size
            };
        }

        private async Task AssertImageNotChangedAsync()
        {
            Assert.AreEqual(OldImageId, _user.ImageFileRecordId);
            Assert.IsEmpty(_mocks.FileStore.Files);
            await _mocks.FileRecordRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(FileRecord));
            await _mocks.FileRecordRepository.DidNotReceiveWithAnyArgs().DeleteAsync(default);
            await AssertNoUserChangeSentAsync();
        }

        private async Task AssertUserChangeSentAsync()
        {
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Group.Entity(nameof(User)), Realtime.Method.EntityChange(nameof(User)),
                Arg.Is<EntityChangeDto<int>>(x => x.EntityId == MockUsers.MemberId && x.Action == EntityChangeAction.Updated), Arg.Any<CancellationToken>());
        }

        private async Task AssertNoUserChangeSentAsync()
        {
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<int>>(null, null, null, CancellationToken.None);
        }
    }
}