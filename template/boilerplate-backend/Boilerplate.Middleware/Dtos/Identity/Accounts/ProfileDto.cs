using System;
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Addresses;
#endif

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ProfileDto
    {
        public int Id { get; set; }

        public string FirstName { get; set; }

        public string LastName { get; set; }

        public string FullName { get; set; }

        public string UserName { get; set; }

        public string Email { get; set; }

        public Guid? ImageFileRecordId { get; set; }

#if GEO
        public GetAddressForViewDto Address { get; set; }
#endif
    }
}