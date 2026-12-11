using System.ComponentModel.DataAnnotations;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class ForgetDeviceDto
    {
        [Required]
        public long? DeviceId { get; set; }
    }
}