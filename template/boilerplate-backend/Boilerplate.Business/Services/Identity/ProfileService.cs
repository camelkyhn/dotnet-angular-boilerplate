using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Helpers.System;
#if GEO
using Boilerplate.Business.Managers.Geo;
#endif
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Addresses;
#endif
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Storage.Repositories;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Stores;

namespace Boilerplate.Business.Services.Identity
{
    public interface IProfileService
    {
        Task<ProfileDto> GetAsync(CancellationToken cancellationToken = default);

        Task<ProfileDto> UpdateAsync(UpdateProfileDto dto, CancellationToken cancellationToken = default);

        Task<ProfileDto> UpdateUserImageAsync(UpdateUserImageDto dto, CancellationToken cancellationToken = default);

        Task<ProfileDto> DeleteUserImageAsync(CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class ProfileService : Service, IProfileService
    {
        private readonly IUserRepository _userRepository;
#if GEO
        private readonly IAddressManager _addressManager;
#endif
        private readonly IRepository<Guid, FileRecord> _fileRecordRepository;
        private readonly IImageProcessingHelper _imageProcessingHelper;
        private readonly IFileStore _fileStore;

        public ProfileService(ServiceContext serviceContext,
            IUserRepository userRepository,
#if GEO
            IAddressManager addressManager,
#endif
            IRepository<Guid, FileRecord> fileRecordRepository,
            IImageProcessingHelper imageProcessingHelper,
            IFileStore fileStore) : base(serviceContext)
        {
            _userRepository = userRepository;
#if GEO
            _addressManager = addressManager;
#endif
            _fileRecordRepository = fileRecordRepository;
            _imageProcessingHelper = imageProcessingHelper;
            _fileStore = fileStore;
        }

        public async Task<ProfileDto> GetAsync(CancellationToken cancellationToken = default)
        {
            return await GetCurrentProfileAsync(cancellationToken);
        }

        public async Task<ProfileDto> UpdateAsync(UpdateProfileDto dto, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
#if GEO
            await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
            {
                var addressId = await SaveAddressAsync(user.AddressId, dto.Address, cancellationToken);
                user.FirstName = dto.FirstName.Trim();
                user.LastName = dto.LastName.Trim();
                user.AddressId = addressId;
                await _userRepository.UpdateAsync(user, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
#else
            user.FirstName = dto.FirstName.Trim();
            user.LastName = dto.LastName.Trim();
            await _userRepository.UpdateAsync(user, cancellationToken);
#endif

            await NotifyEntityChangeAsync(nameof(User), user.Id, EntityChangeAction.Updated);

            return await GetCurrentProfileAsync(cancellationToken);
        }

        public async Task<ProfileDto> UpdateUserImageAsync(UpdateUserImageDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.File.Length > Constants.FileRecords.MaximumImageLength)
            {
                throw new ModelValidationException(nameof(dto.File), Errors.ImageTooLarge);
            }

            ImageProcessingResult image;
            await using (var stream = new MemoryStream())
            {
                await dto.File.CopyToAsync(stream, cancellationToken);
                stream.Position = 0;
                image = _imageProcessingHelper.CreateSquareImage(stream, dto.X, dto.Y, dto.Size);
            }

            if (!image.IsSucceeded)
            {
                throw new ModelValidationException(image.ErrorKey == Errors.InvalidCropArea ? nameof(dto.Size) : nameof(dto.File), image.ErrorKey);
            }

            var user = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
            var fileRecord = new FileRecord
            {
                Id = Guid.CreateVersion7(),
                Name = GetImageName(dto.File.FileName),
                OriginalName = GetOriginalName(dto.File.FileName),
                ContentType = ImageProcessingHelper.OutputContentType,
                ContentLength = image.Content.Length
            };
            await _fileStore.WriteAsync(fileRecord.Id, image.Content, cancellationToken);
            try
            {
                await using var transaction = await _userRepository.BeginTransactionAsync(cancellationToken);
                await _fileRecordRepository.CreateAsync(fileRecord, cancellationToken);
                await ReplaceUserImageAsync(user, fileRecord.Id, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                _fileStore.Delete(fileRecord.Id);
                throw;
            }

            await NotifyEntityChangeAsync(nameof(User), user.Id, EntityChangeAction.Updated);

            return await GetCurrentProfileAsync(cancellationToken);
        }

        public async Task<ProfileDto> DeleteUserImageAsync(CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
            if (user.ImageFileRecordId != null)
            {
                await using (var transaction = await _userRepository.BeginTransactionAsync(cancellationToken))
                {
                    await ReplaceUserImageAsync(user, null, cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }

                await NotifyEntityChangeAsync(nameof(User), user.Id, EntityChangeAction.Updated);
            }

            return await GetCurrentProfileAsync(cancellationToken);
        }

        private async Task<ProfileDto> GetCurrentProfileAsync(CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
            var profile = Mapper.Map<ProfileDto>(user);
            profile.FullName = user.FirstName + " " + user.LastName;
#if GEO
            if (user.AddressId != null)
            {
                profile.Address = await FindAddressAsync(user.AddressId.Value, cancellationToken);
            }

#endif
            return profile;
        }

#if GEO
        private async Task<GetAddressForViewDto> FindAddressAsync(int addressId, CancellationToken cancellationToken)
        {
            try
            {
                return await _addressManager.GetAsync(addressId, cancellationToken);
            }
            catch (NotFoundException)
            {
                return null;
            }
        }

        private async Task<int?> SaveAddressAsync(int? addressId, CreateOrUpdateAddressDto dto, CancellationToken cancellationToken)
        {
            if (dto == null)
            {
                if (addressId != null)
                {
                    await _addressManager.DeleteAsync(addressId.Value, cancellationToken);
                }

                return null;
            }

            dto.Id = addressId;
            try
            {
                var address = await _addressManager.CreateOrUpdateAsync(dto, cancellationToken);
                return address.Id;
            }
            catch (ModelValidationException exception)
            {
                throw exception.WithFieldPrefix(nameof(UpdateProfileDto.Address));
            }
        }

#endif
        private async Task ReplaceUserImageAsync(User user, Guid? imageFileRecordId, CancellationToken cancellationToken)
        {
            var oldImageFileRecordId = user.ImageFileRecordId;
            user.ImageFileRecordId = imageFileRecordId;
            await _userRepository.UpdateAsync(user, cancellationToken);
            if (oldImageFileRecordId != null)
            {
                await _fileRecordRepository.DeleteAsync(oldImageFileRecordId.Value, cancellationToken);
            }
        }

        private static string GetImageName(string fileName)
        {
            var name = Path.GetFileNameWithoutExtension(fileName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                name = nameof(User) + "Image";
            }

            var maximumNameLength = MaxLengths.MediumText - ImageProcessingHelper.OutputExtension.Length;
            return (name.Length > maximumNameLength ? name[..maximumNameLength] : name) + ImageProcessingHelper.OutputExtension;
        }

        private static string GetOriginalName(string fileName)
        {
            var name = Path.GetFileName(fileName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return null;
            }

            return name.Length > MaxLengths.LargeText ? name[..MaxLengths.LargeText] : name;
        }
    }
}