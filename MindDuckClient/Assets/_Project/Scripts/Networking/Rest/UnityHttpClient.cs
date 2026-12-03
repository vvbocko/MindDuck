using System.Threading;
using System.Threading.Tasks;

using UnityEngine;
using UnityEngine.Networking;

namespace MindDuck.Client.Networking
{
    public class UnityHttpClient : IHttpClient
    {
        private readonly string _baseUrl;

        public UnityHttpClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
        }

        public async Task<string> GetAsync(
            string url,
            CancellationToken cancellationToken = default)
        {
            using var request = UnityWebRequest.Get(_baseUrl + url);

            return await SendAsync(request, cancellationToken);
        }

        public async Task<string> PostAsync(
            string url,
            CancellationToken cancellationToken = default)
        {
            using var request = new UnityWebRequest(
                _baseUrl + url,
                UnityWebRequest.kHttpVerbPOST);

            request.downloadHandler = new DownloadHandlerBuffer();

            return await SendAsync(request, cancellationToken);
        }

        private static async Task<string> SendAsync(
            UnityWebRequest request,
            CancellationToken cancellationToken)
        {
            var operation = request.SendWebRequest();

            while (!operation.isDone)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"HTTP {request.responseCode}: {request.error}");
            }

            return request.downloadHandler?.text;
        }
    }
}
