using OnePieceLab3;
using System.Collections.Generic;

namespace OnePieceLab3.Repositories;

// CRUD для сутності гри + запит списку матчів за ID учасника.
public interface IGameRepository
{
    Game Create(Game game);
    IReadOnlyList<Game> GetAll();
    Game? GetById(long id);
    IReadOnlyList<Game> GetByPlayerId(long playerId);
    void Update(Game game);
    bool Delete(long id);
}
