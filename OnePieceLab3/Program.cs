using System;
using OnePieceLab3.Data;
using OnePieceLab3.Repositories;
using OnePieceLab3.Services;

namespace OnePieceLab3;

internal static class Program
{
    private static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (args.Length > 0 && args[0] == "--test")
        {
            SelfTests.Run();
            return;
        }

        // 1) Data -> Repository -> Service. Program НЕ працює зі списками напряму.
        DbContext context = new DbContext();
        IPlayerRepository playerRepository = new PlayerRepository(context);
        IGameRepository gameRepository = new GameRepository(context);
        IPlayerService playerService = new PlayerService(playerRepository);
        IGameService gameService = new GameService(gameRepository, playerRepository);

        Console.WriteLine("=== ONE PIECE | ЛАБОРАТОРНА РОБОТА №3 ===");
        Console.WriteLine("\n1. Початкові записи, створені у DbContext:");
        PrintPlayers(playerService);
        PrintGames(gameService.ReadGames());

        // 2) CREATE: створюємо три різні типи гравців через Service.
        GameAccount luffy = playerService.CreateAccount(AccountKind.Streak, "Монкі Д. Луффі");
        GameAccount zoro = playerService.CreateAccount(AccountKind.Protected, "Ророноа Зоро");
        GameAccount sanji = playerService.CreateAccount(AccountKind.Standard, "Санджі");

        Console.WriteLine("\n2. Усі гравці після створення:");
        PrintPlayers(playerService);

        // 3) CREATE: створюємо матч; FINISH: у DbContext записується його результат.
        Game match1 = Play(gameService, GameKind.Standard, luffy, zoro, luffy, 20);
        Play(gameService, GameKind.Standard, luffy, sanji, luffy, 20);
        Play(gameService, GameKind.Standard, luffy, zoro, luffy, 20);
        Play(gameService, GameKind.Training, luffy, sanji, sanji);
        Play(gameService, GameKind.OneSided, zoro, sanji, zoro, 40, zoro);
        Play(gameService, GameKind.Standard, zoro, sanji, sanji, 400);
        Play(gameService, GameKind.OneSided, luffy, zoro, zoro, 50, luffy);
        Play(gameService, GameKind.Standard, luffy, zoro, zoro, 20);

        // 4) UPDATE: оновлюємо примітку вже зіграного матчу через GameService.
        gameService.UpdateGameNote(match1.Id, "Перша дуель Луффі та Зоро");

        // 5) DELETE: видаляємо ТІЛЬКИ чернетку матчу, щоб не зламати статистику.
        Game draft = gameService.CreateGame(GameKind.Training, zoro.Id, sanji.Id);
        bool draftDeleted = gameService.DeleteGame(draft.Id);
        Console.WriteLine($"\n3. Незіграний матч #{draft.Id} видалено: {draftDeleted}");

        // 6) CRUD гравців: створення, читання, оновлення і видалення окремого персонажа.
        GameAccount temp = playerService.CreateAccount(AccountKind.Standard, "Чоппер");
        playerService.RenameAccount(temp.Id, "Тоні Тоні Чоппер");
        Console.WriteLine($"Оновлено ім'я: {playerService.ReadAccountById(temp.Id).UserName}");
        Console.WriteLine($"Тимчасового гравця видалено: {playerService.DeleteAccount(temp.Id)}");

        // 7) READ: усі матчі конкретного гравця та всі матчі бази.
        Console.WriteLine($"\n4. Ігри гравця {luffy.UserName} за ID {luffy.Id}:");
        PrintGames(gameService.ReadPlayerGamesByPlayerId(luffy.Id));

        Console.WriteLine("\n5. Усі збережені ігри у DbContext:");
        PrintGames(gameService.ReadGames());

        // 8) Збережено попередній функціонал: статистика через GetStats.
        Console.WriteLine("\n6. Статистика усіх гравців (метод GetStats):");
        foreach (GameAccount player in playerService.ReadAccounts())
            player.GetStats();

        Console.WriteLine("\n7. Контроль рейтингів після матчів:");
        Console.WriteLine($"Луффі: {luffy.CurrentRating} (очікувано 100)");
        Console.WriteLine($"Зоро: {zoro.CurrentRating} (очікувано 21)");
        Console.WriteLine($"Санджі: {sanji.CurrentRating} (очікувано 480)");
        Console.WriteLine("\nАвтоматичні перевірки: dotnet run -- --test");
    }

    private static Game Play(IGameService games, GameKind kind,
        GameAccount first, GameAccount second, GameAccount winner,
        int rating = 0, GameAccount? ratedPlayer = null)
    {
        Game game = games.CreateGame(kind, first.Id, second.Id, rating, ratedPlayer?.Id);
        games.FinishGame(game.Id, winner.Id);
        return game;
    }

    private static void PrintPlayers(IPlayerService players)
    {
        foreach (GameAccount player in players.ReadAccounts())
            Console.WriteLine($"ID: {player.Id} | {player.UserName} | {player.AccountType} | " +
                              $"Рейтинг: {player.CurrentRating} | Ігор: {player.GamesCount}");
    }

    private static void PrintGames(System.Collections.Generic.IReadOnlyList<Game> games)
    {
        foreach (Game game in games)
        {
            string winner = !game.IsFinished ? "Ще не зіграно" :
                game.FirstPlayerWon == true ? game.FirstPlayer.UserName : game.SecondPlayer.UserName;
            string note = game.Note is null ? "" : $" | Примітка: {game.Note}";
            Console.WriteLine($"ID: {game.Id} | {game.GameType} | " +
                              $"{game.FirstPlayer.UserName} vs {game.SecondPlayer.UserName} | " +
                              $"Ставка: {game.BaseRating} | Переможець: {winner}{note}");
        }
    }
}
