using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Middleware.Dtos.Identity.Accounts
{
    public class UpdateUserImageDto
    {
        [Required]
        public IFormFile File { get; set; }

        [Range(0, int.MaxValue)]
        public int X { get; set; }

        [Range(0, int.MaxValue)]
        public int Y { get; set; }

        [Range(1, int.MaxValue)]
        public int Size { get; set; }
    }
}