using Boilerplate.Middleware.Mapping;
using Boilerplate.Middleware.Web;

namespace Boilerplate.Tests.Mocks.Components
{
    public static class MockMapper
    {
        public static readonly MapperConfiguration Configuration = new();

        public static Mapper Create(AppSession session = null)
        {
            return new Mapper(Configuration, session ?? MockAppSession.Create());
        }
    }
}