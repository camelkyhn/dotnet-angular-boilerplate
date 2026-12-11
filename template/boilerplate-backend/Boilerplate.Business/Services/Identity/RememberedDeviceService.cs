using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Storage.Repositories.Identity;

namespace Boilerplate.Business.Services.Identity
{
    public interface IRememberedDeviceService
    {
        Task<List<RememberedDeviceDto>> GetListAsync(CancellationToken cancellationToken = default);

        Task ForgetAsync(ForgetDeviceDto dto, CancellationToken cancellationToken = default);

        Task ForgetAllAsync(CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class RememberedDeviceService : Service, IRememberedDeviceService
    {
        private const string DeviceEntityName = "Device";

        private readonly IUserRepository _userRepository;
        private readonly IUserDeviceRepository _userDeviceRepository;
        private readonly IUserDeviceManager _userDeviceManager;

        public RememberedDeviceService(ServiceContext serviceContext, IUserRepository userRepository, IUserDeviceRepository userDeviceRepository, IUserDeviceManager userDeviceManager) : base(serviceContext)
        {
            _userRepository = userRepository;
            _userDeviceRepository = userDeviceRepository;
            _userDeviceManager = userDeviceManager;
        }

        public async Task<List<RememberedDeviceDto>> GetListAsync(CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken) ?? throw new NotFoundException(nameof(User));
            return await _userDeviceManager.GetRememberedListAsync(user, cancellationToken);
        }

        public async Task ForgetAsync(ForgetDeviceDto dto, CancellationToken cancellationToken = default)
        {
            var forgottenCount = await _userDeviceRepository.ForgetTwoFactorAsync(AppSession.UserId.GetValueOrDefault(), dto.DeviceId.GetValueOrDefault(), cancellationToken);
            if (forgottenCount == 0)
            {
                throw new NotFoundException(DeviceEntityName);
            }
        }

        public async Task ForgetAllAsync(CancellationToken cancellationToken = default)
        {
            await _userDeviceRepository.ForgetTwoFactorAsync(AppSession.UserId.GetValueOrDefault(), cancellationToken: cancellationToken);
        }
    }
}