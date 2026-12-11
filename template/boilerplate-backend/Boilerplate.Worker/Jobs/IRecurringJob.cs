using System;
using System.Threading;
using System.Threading.Tasks;

namespace Boilerplate.Worker.Jobs
{
    public interface IRecurringJob
    {
        TimeSpan Interval { get; }

        Task RunAsync(CancellationToken cancellationToken);
    }
}