using Boilerplate.Middleware.Web;
using Boilerplate.Tests.Mocks.Data;

namespace Boilerplate.Tests.Mocks.Components
{
    public static class MockAppSession
    {
        public static AppSession Create(int? userId = MockUsers.AdminId)
        {
            return new AppSession { UserId = userId };
        }
    }
}
