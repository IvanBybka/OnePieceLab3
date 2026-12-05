using OnePieceLab3;
using System;
using System.Collections.Generic;
using System.Linq;
using OnePieceLab3.Data;

namespace OnePieceLab3.Repositories;

public sealed class GameRepository : IGameRepository
{
    private readonly DbContext _context;

    public GameRepository(DbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public Game Create(Game game)
    {
        if (game is null)
            throw new ArgumentNullException(nameof(game));
        if (_context.Games.Any(g => g.Id == game.Id))
            throw new InvalidOperationException("Гра з таким ID вже є в базі.");
        if (!_context.Players.Any(p => ReferenceEquals(p, game.FirstPlayer)) ||
            !_context.Players.Any(p => ReferenceEquals(p, game.SecondPlayer)))
            throw new InvalidOperationException("Обидва учасники гри повинні бути в базі.");

        _context.Games.Add(game);
        return game;
    }

    public IReadOnlyList<Game> GetAll() => _context.Games.ToList();

    public Game? GetById(long id) => _context.Games.FirstOrDefault(g => g.Id == id);

    public IReadOnlyList<Game> GetByPlayerId(long playerId) =>
        _context.Games.Where(g => g.FirstPlayer.Id == playerId ||
                                  g.SecondPlayer.Id == playerId).ToList();

    public void Update(Game game)
    {
        if (game is null)
            throw new ArgumentNullException(nameof(game));
        int index = _context.Games.FindIndex(g => g.Id == game.Id);
        if (index < 0)
            throw new KeyNotFoundException("Гру для оновлення не знайдено.");
        if (!ReferenceEquals(_context.Games[index], game))
            throw new InvalidOperationException("Не можна підміняти об'єкт збереженої гри.");

        _context.Games[index] = game;
    }

    public bool Delete(long id)
    {
        int index = _context.Games.FindIndex(g => g.Id == id);
        if (index < 0)
            return false;
        // Зіграні матчі не видаляємо, бо від них залежать рейтинг та історія.
        if (_context.Games[index].HasAnyResult)
            throw new InvalidOperationException("Не можна видалити зіграну гру; дозволено видаляти лише незавершені матчі.");

        _context.Games.RemoveAt(index);
        return true;
    }
}
