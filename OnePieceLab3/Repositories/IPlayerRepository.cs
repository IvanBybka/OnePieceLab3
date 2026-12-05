using OnePieceLab3;
using System.Collections.Generic;

namespace OnePieceLab3.Repositories;

// CRUD для сутності гравця. Service знає тільки цей контракт.
public interface IPlayerRepository
{
    GameAccount Create(GameAccount player);
    IReadOnlyList<GameAccount> GetAll();
    GameAccount? GetById(long id);
    void Update(GameAccount player);
    bool Delete(long id);
}
