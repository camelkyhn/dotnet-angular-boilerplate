using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Middleware.Exceptions
{
    public class NotFoundException : BusinessException
    {
        public NotFoundException(string message) : base(Errors.NotFound, message, StatusCodes.Status404NotFound)
        {
        }
    }
}
