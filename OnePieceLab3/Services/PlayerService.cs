using OnePieceLab3;
using System;
using System.Collections.Generic;
using OnePieceLab3.Repositories;

namespace OnePieceLab3.Services;

public sealed class PlayerService : IPlayerService
{
    private readonly IPlayerRepository _players;

    // Залежність від інтерфейсу, а не конкретного PlayerRepository.
    public PlayerService(IPlayerRepository players)
    {
        _players = players ?? throw new ArgumentNullException(nameof(players));
    }

    public GameAccount CreateAccount(AccountKind kind, string userName, int initialRating = 100)
    {
        GameAccount player = kind switch
        {
            AccountKind.Standard => new StandardAccount(userName, initialRating),
            AccountKind.Protected => new ProtectedAccount(userName, initialRating),
            AccountKind.Streak => new StreakAccount(userName, initialRating),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), "Невідомий тип акаунта.")
        };

        return _players.Create(player);
    }

    public IReadOnlyList<GameAccount> ReadAccounts() => _players.GetAll();

    public GameAccount ReadAccountById(long id) => _players.GetById(id)
        ?? throw new KeyNotFoundException($"Гравця з ID {id} не знайдено.");

    public void RenameAccount(long id, string newName)
    {
        GameAccount player = ReadAccountById(id);
        player.Rename(newName);
        _players.Update(player);
    }

    public bool DeleteAccount(long id) => _players.Delete(id);
}
