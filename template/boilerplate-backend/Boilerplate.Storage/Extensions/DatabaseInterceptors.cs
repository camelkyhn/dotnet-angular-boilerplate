using Boilerplate.Storage.Interceptors;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Extensions
{
    public static class DatabaseInterceptors
    {
        public static DbContextOptionsBuilder AddDatabaseInterceptors(this DbContextOptionsBuilder optionsBuilder)
        {
            return optionsBuilder.AddInterceptors(EntityAuditInterceptor.Instance, CommittedActionInterceptor.Instance);
        }
    }
}