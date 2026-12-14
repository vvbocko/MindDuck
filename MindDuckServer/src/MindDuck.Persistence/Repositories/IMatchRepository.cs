using System.Threading;
using System.Threading.Tasks;

namespace MindDuck.Persistence;

public interface IMatchRepository
{
    // tworzy nowy wpis gry w bazie
    Task CreateMatchAsync(
        string matchId,
        int player1Id,
        int player2Id,
        CancellationToken cancellationToken = default);

    // dopisuje ruchy z przebiegu gry
    Task AppendEventsAsync(
        string matchId,
        int actorPlayerId,
        List<string> events,
        CancellationToken cancellationToken = default);

    // zapisuje wynik, powód i czas zakończenia gry
    Task FinishMatchAsync(
        string matchId,
        string winner,
        string reason,
        DateTimeOffset finishedAt,
        CancellationToken cancellationToken = default);

    // pobiera ostatnie mecze
    Task<List<MatchResult>> GetRecentAsync(int limit, CancellationToken cancellationToken = default);
}