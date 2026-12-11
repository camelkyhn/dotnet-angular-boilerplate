using Microsoft.AspNetCore.Http;

namespace Boilerplate.Middleware.Exceptions
{
    public class BusinessRuleException : BusinessException
    {
        public BusinessRuleException(string messageKey, int statusCode = StatusCodes.Status422UnprocessableEntity) : base(messageKey, messageKey, statusCode)
        {
        }
    }
}