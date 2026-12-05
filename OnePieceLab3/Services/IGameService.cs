using OnePieceLab3;
using System.Collections.Generic;

namespace OnePieceLab3.Services;

// Сервіс керує правилами матчу, а зберігає дані через IGameRepository.
public interface IGameService
{
    Game CreateGame(GameKind kind, long firstPlayerId, long secondPlayerId,
        int rating = 0, long? ratedPlayerId = null);
    void FinishGame(long gameId, long winnerPlayerId);
    IReadOnlyList<Game> ReadGames();
    Game ReadGameById(long id);
    IReadOnlyList<Game> ReadPlayerGamesByPlayerId(long playerId);
    void UpdateGameNote(long gameId, string? note);
    bool DeleteGame(long gameId);
}
