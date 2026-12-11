using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo.Addresses;
using Boilerplate.Middleware.Entities.Geo;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Repositories;
using Boilerplate.Storage.Repositories.Geo;

namespace Boilerplate.Business.Managers.Geo
{
    public interface IAddressManager
    {
        Task<GetAddressForViewDto> GetAsync(int id, CancellationToken cancellationToken = default);

        Task<AddressDto> CreateOrUpdateAsync(CreateOrUpdateAddressDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class AddressManager : IAddressManager
    {
        private readonly IRepository<int, Address> _addressRepository;
        private readonly ICityRepository _cityRepository;
        private readonly IMapper _mapper;

        public AddressManager(IRepository<int, Address> addressRepository, ICityRepository cityRepository, IMapper mapper)
        {
            _addressRepository = addressRepository;
            _cityRepository = cityRepository;
            _mapper = mapper;
        }

        public async Task<GetAddressForViewDto> GetAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _addressRepository.GetAsSelectedAsync(id, _mapper.GetProjection<Address, GetAddressForViewDto>(), cancellationToken);
            if (entity == null)
            {
                throw new NotFoundException(nameof(Address));
            }

            return entity;
        }

        public async Task<AddressDto> CreateOrUpdateAsync(CreateOrUpdateAddressDto dto, CancellationToken cancellationToken = default)
        {
            await ValidateAsync(dto, cancellationToken);
            Normalize(dto);
            var entity = dto.Id == null ? await _addressRepository.CreateAsync(dto, cancellationToken) : await _addressRepository.UpdateAsync(dto, cancellationToken);
            if (entity == null)
            {
                throw new NotFoundException(nameof(Address));
            }

            return _mapper.Map<AddressDto>(entity);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var isDeleted = await _addressRepository.DeleteAsync(id, cancellationToken);
            if (!isDeleted)
            {
                throw new NotFoundException(nameof(Address));
            }
        }

        private async Task ValidateAsync(CreateOrUpdateAddressDto dto, CancellationToken cancellationToken = default)
        {
            var city = await _cityRepository.FirstOrDefaultAsync(c => c.Id == dto.CityId, cancellationToken);
            if (city == null)
            {
                throw new ModelValidationException(nameof(dto.CityId), Errors.InvalidCity);
            }
        }

        private static void Normalize(CreateOrUpdateAddressDto dto)
        {
            dto.FirstLine = dto.FirstLine.Trim();
            dto.SecondLine = string.IsNullOrWhiteSpace(dto.SecondLine) ? null : dto.SecondLine.Trim();
            dto.PostalCode = string.IsNullOrWhiteSpace(dto.PostalCode) ? null : dto.PostalCode.Trim();
        }
    }
}