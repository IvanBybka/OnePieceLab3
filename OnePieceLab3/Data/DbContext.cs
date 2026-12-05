using OnePieceLab3;
using System.Collections.Generic;

namespace OnePieceLab3.Data;

// Це НЕ Entity Framework і НЕ SQL: контекст лише імітує базу у пам'яті.
// Дані доступні лише Repository-класам всередині проєкту.
public sealed class DbContext
{
    internal List<GameAccount> Players { get; } = new();
    internal List<Game> Games { get; } = new();

    public DbContext(bool seedData = true)
    {
        if (seedData)
            Seed();
    }

    private void Seed()
    {
        GameAccount nami = new StandardAccount("Намі", 100);
        GameAccount usopp = new ProtectedAccount("Усопп", 100);
        Players.Add(nami);
        Players.Add(usopp);

        Game openingGame = GameFactory.CreateTrainingGame(nami, usopp);
        nami.WinGame(openingGame);
        usopp.LoseGame(openingGame);
        openingGame.UpdateNote("Початковий тренувальний матч, створений DbContext");
        Games.Add(openingGame);
    }
}
