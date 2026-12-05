using OnePieceLab3;
using System;
using System.Collections.Generic;
using System.Linq;
using OnePieceLab3.Data;

namespace OnePieceLab3.Repositories;

public sealed class PlayerRepository : IPlayerRepository
{
    private readonly DbContext _context;

    public PlayerRepository(DbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public GameAccount Create(GameAccount player)
    {
        if (player is null)
            throw new ArgumentNullException(nameof(player));
        if (_context.Players.Any(p => p.Id == player.Id))
            throw new InvalidOperationException("Гравець із таким ID вже є в базі.");

        _context.Players.Add(player);
        return player;
    }

    public IReadOnlyList<GameAccount> GetAll() => _context.Players.ToList();

    public GameAccount? GetById(long id) => _context.Players.FirstOrDefault(p => p.Id == id);

    public void Update(GameAccount player)
    {
        if (player is null)
            throw new ArgumentNullException(nameof(player));
        int index = _context.Players.FindIndex(p => p.Id == player.Id);
        if (index < 0)
            throw new KeyNotFoundException("Гравця для оновлення не знайдено.");
        if (!ReferenceEquals(_context.Players[index], player))
            throw new InvalidOperationException("Не можна підміняти об'єкт гравця: ігри зберігають посилання на нього.");

        _context.Players[index] = player;
    }

    public bool Delete(long id)
    {
        int index = _context.Players.FindIndex(p => p.Id == id);
        if (index < 0)
            return false;
        if (_context.Games.Any(g => g.FirstPlayer.Id == id || g.SecondPlayer.Id == id))
            throw new InvalidOperationException("Не можна видалити гравця, який є учасником збережених ігор.");

        _context.Players.RemoveAt(index);
        return true;
    }
}
