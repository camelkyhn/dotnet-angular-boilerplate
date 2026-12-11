using System;

namespace Boilerplate.Middleware.Exceptions
{
    public abstract class BusinessException : Exception
    {
        public string MessageKey { get; }

        public int StatusCode { get; }

        protected BusinessException(string messageKey, string message, int statusCode) : base(message)
        {
            MessageKey = messageKey;
            StatusCode = statusCode;
        }
    }
}