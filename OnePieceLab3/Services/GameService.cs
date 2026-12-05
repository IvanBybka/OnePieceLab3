using OnePieceLab3;
using System;
using System.Collections.Generic;
using OnePieceLab3.Repositories;

namespace OnePieceLab3.Services;

public sealed class GameService : IGameService
{
    private readonly IGameRepository _games;
    private readonly IPlayerRepository _players;

    // Dependency Injection: сервіс отримує лише інтерфейси Repository.
    public GameService(IGameRepository games, IPlayerRepository players)
    {
        _games = games ?? throw new ArgumentNullException(nameof(games));
        _players = players ?? throw new ArgumentNullException(nameof(players));
    }

    public Game CreateGame(GameKind kind, long firstPlayerId, long secondPlayerId,
        int rating = 0, long? ratedPlayerId = null)
    {
        GameAccount first = RequirePlayer(firstPlayerId);
        GameAccount second = RequirePlayer(secondPlayerId);

        if (ReferenceEquals(first, second))
            throw new ArgumentException("Не можна створити матч гравця із самим собою.");
        if (rating < 0)
            throw new ArgumentOutOfRangeException(nameof(rating), "Рейтинг не може бути від'ємним.");

        Game game;
        switch (kind)
        {
            case GameKind.Standard:
                if (ratedPlayerId.HasValue)
                    throw new ArgumentException("Звичайній грі не потрібен окремий рейтинговий гравець.");
                game = GameFactory.CreateStandardGame(first, second, rating);
                break;

            case GameKind.Training:
                if (rating != 0 || ratedPlayerId.HasValue)
                    throw new ArgumentException("Тренувальна гра не може мати ставки або рейтингового гравця.");
                game = GameFactory.CreateTrainingGame(first, second);
                break;

            case GameKind.OneSided:
            {
                if (!ratedPlayerId.HasValue)
                    throw new ArgumentException("Вкажіть ID рейтингового гравця.", nameof(ratedPlayerId));
                GameAccount ratedPlayer = RequirePlayer(ratedPlayerId.Value);
                game = GameFactory.CreateOneSidedGame(first, second, rating, ratedPlayer);
                break;
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), "Невідомий тип гри.");
        }

        // Створено незавершений матч у сховищі. Рейтинг зміниться лише при FinishGame.
        return _games.Create(game);
    }

    public void FinishGame(long gameId, long winnerPlayerId)
    {
        Game game = ReadGameById(gameId);
        if (game.HasAnyResult)
            throw new InvalidOperationException("Результат матчу вже записаний.");

        GameAccount first = RequirePlayer(game.FirstPlayer.Id);
        GameAccount second = RequirePlayer(game.SecondPlayer.Id);
        if (!ReferenceEquals(game.FirstPlayer, first) || !ReferenceEquals(game.SecondPlayer, second))
            throw new InvalidOperationException("Учасників матчу було змінено поза сховищем.");

        GameAccount winner = winnerPlayerId == first.Id ? first :
            winnerPlayerId == second.Id ? second :
            throw new ArgumentException("Переможець не є учасником матчу.", nameof(winnerPlayerId));
        GameAccount loser = ReferenceEquals(winner, first) ? second : first;

        // Обидві сторони проходять перевірки ДО внесення результатів.
        winner.ValidateNextResult(game, true);
        loser.ValidateNextResult(game, false);

        winner.WinGame(game);
        loser.LoseGame(game);

        // Чітко показуємо операції UPDATE на Repository-рівні.
        _players.Update(winner);
        _players.Update(loser);
        _games.Update(game);
    }

    public IReadOnlyList<Game> ReadGames() => _games.GetAll();

    public Game ReadGameById(long id) => _games.GetById(id)
        ?? throw new KeyNotFoundException($"Гру з ID {id} не знайдено.");

    public IReadOnlyList<Game> ReadPlayerGamesByPlayerId(long playerId)
    {
        _ = RequirePlayer(playerId);
        return _games.GetByPlayerId(playerId);
    }

    public void UpdateGameNote(long gameId, string? note)
    {
        Game game = ReadGameById(gameId);
        game.UpdateNote(note);
        _games.Update(game);
    }

    public bool DeleteGame(long gameId) => _games.Delete(gameId);

    private GameAccount RequirePlayer(long id) => _players.GetById(id)
        ?? throw new KeyNotFoundException($"Гравця з ID {id} не знайдено.");
}
