using System.Collections.Generic;

namespace Boilerplate.Storage.Models
{
    public sealed class AnnouncementDelivery
    {
        public IReadOnlyList<int> UserIdList { get; }
        public int EmailCount { get; }

        public AnnouncementDelivery(IReadOnlyList<int> userIdList, int emailCount)
        {
            UserIdList = userIdList;
            EmailCount = emailCount;
        }
    }
}