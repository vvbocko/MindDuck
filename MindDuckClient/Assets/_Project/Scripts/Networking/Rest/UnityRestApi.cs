using UnityEngine;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using MindDuck.Contracts;


namespace MindDuck.Client.Networking
{
    public class UnityRestApi : IRestApi
    {
        private readonly IHttpClient _http;

        public UnityRestApi(IHttpClient http)
        {
            _http = http;
        }

        public async Task<CreateRoomResponse> CreateRoom(
            CancellationToken cancellationToken = default)
        {
            var jsonResponse = await _http.PostAsync(
                "/api/rooms",
                cancellationToken);

            Debug.Log($"Odpowiedź z serwera: {jsonResponse}");

            JObject json = JObject.Parse(jsonResponse);
            string roomCode = (string)json["roomCode"];
            Debug.Log($"Utworzono pokój: {roomCode}\n");
            return JsonConvert.DeserializeObject<CreateRoomResponse>(jsonResponse);
        }

        // public async Task<RoomInfoDto> GetRoomInfo(
        //     string roomCode,
        //     CancellationToken cancellationToken = default)
        // {
        //     var json = await _http.GetAsync(
        //         $"/api/rooms/{roomCode}",
        //         cancellationToken);

        //     return JsonUtility.FromJson<RoomInfoDto>(json);
        // }

        // public async Task<MatchSummaryDto> GetMatchSummary(
        //     CancellationToken cancellationToken = default)
        // {
        //     var json = await _http.GetAsync(
        //         "/api/match/summary",
        //         cancellationToken);

        //     return JsonUtility.FromJson<MatchSummaryDto>(json);
        // }

        // public async Task<MatchEventDto> GetMatchEvent(
        //     string id,
        //     CancellationToken cancellationToken = default)
        // {
        //     var json = await _http.GetAsync(
        //         $"/api/match/events/{id}",
        //         cancellationToken);

        //     return JsonUtility.FromJson<MatchEventDto>(json);
        // }

        // public async Task<HealthResponse> CheckHealth(
        //     CancellationToken cancellationToken = default)
        // {
        //     var json = await _http.GetAsync(
        //         "/api/health",
        //         cancellationToken);

        //     return JsonUtility.FromJson<HealthResponse>(json);
        // }
    }
}

