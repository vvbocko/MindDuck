using System.Threading;
using System.Threading.Tasks;

using MindDuck.Contracts;

namespace MindDuck.Client.Networking
{
    public interface IRestApi
    {
        Task<CreateRoomResponse> CreateRoom(CancellationToken cancellationToken = default);
        // RoomInfoDto GetRoomInfo(string roomCode);
        // MatchSummaryDto GetMatchSummary();
        // MatchEventDto GetMatchEvent(string id);
        // HealthResponse CheckHealth();
    }
}
