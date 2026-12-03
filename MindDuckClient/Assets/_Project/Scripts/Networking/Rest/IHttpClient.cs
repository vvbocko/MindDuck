using System.Threading;
using System.Threading.Tasks;

namespace MindDuck.Client.Networking
{
    public interface IHttpClient
    {
        Task<string> GetAsync(
            string url,
            CancellationToken cancellationToken = default);

        Task<string> PostAsync(
            string url,
            CancellationToken cancellationToken = default);
    }
}
