using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OnePieceLab3.Data;
using OnePieceLab3.Repositories;
using OnePieceLab3.Services;

namespace OnePieceLab3;

internal static class SelfTests
{
    private static int _passed;

    public static void Run()
    {
        LegacyLab2Tests.Run();
        _passed = 0;
        Console.WriteLine("\n=== Перевірки лабораторної роботи №3 ===");
        CheckSeedAndRepositoryCrud();
        CheckServiceBusinessRules();
        CheckErrorHandlingAndAtomicity();
        Console.WriteLine($"\nУспішно виконано {_passed} перевірок.");
    }

    private static void CheckSeedAndRepositoryCrud()
    {
        DbContext db = new DbContext();
        IPlayerRepository playerRepo = new PlayerRepository(db);
        IGameRepository gameRepo = new GameRepository(db);
        IPlayerService players = new PlayerService(playerRepo);
        IGameService games = new GameService(gameRepo, playerRepo);

        Check(players.ReadAccounts().Count == 2, "DbContext заповнений двома початковими гравцями");
        Check(games.ReadGames().Count == 1, "DbContext заповнений початковою грою");
        Game seeded = games.ReadGames()[0];
        Check(seeded.IsFinished && seeded is TrainingGame, "Початкова гра завершена та тренувальна");
        Check(seeded.FirstPlayer.GamesCount == 1 && seeded.SecondPlayer.GamesCount == 1,
            "Початкова гра є в статистиці обох учасників");

        GameAccount luffy = players.CreateAccount(AccountKind.Streak, "Монкі Д. Луффі", 100);
        GameAccount zoro = players.CreateAccount(AccountKind.Protected, "Ророноа Зоро", 100);
        GameAccount sanji = players.CreateAccount(AccountKind.Standard, "Санджі", 100);
        Check(players.ReadAccounts().Count == 5, "CreateAccount додає гравців через Repository");
        Check(luffy is StreakAccount && zoro is ProtectedAccount && sanji is StandardAccount,
            "Наслідування акаунтів з ЛР №2 збережено");
        Check(luffy.Id != zoro.Id && zoro.Id != sanji.Id && luffy.Id != sanji.Id,
            "У кожного гравця унікальний ID");
        Check(ReferenceEquals(players.ReadAccountById(luffy.Id), luffy),
            "ReadAccountById дістає потрібного гравця");

        IReadOnlyList<GameAccount> snapshot = players.ReadAccounts();
        GameAccount temporary = players.CreateAccount(AccountKind.Standard, "Чоппер");
        Check(snapshot.Count == 5 && players.ReadAccounts().Count == 6,
            "GetAll повертає копію списку, не відкриваючи DbContext");
        players.RenameAccount(temporary.Id, "Тоні Тоні Чоппер");
        Check(players.ReadAccountById(temporary.Id).UserName == "Тоні Тоні Чоппер",
            "Update гравця змінює ім'я через Service/Repository");
        Expect<ArgumentException>(() => players.RenameAccount(temporary.Id, "  "),
            "Не дозволено порожнє ім'я під час Update");
        Expect<InvalidOperationException>(() => playerRepo.Create(luffy),
            "Repository не дозволяє дублювати ID гравця");
        Check(players.DeleteAccount(temporary.Id), "Delete видаляє гравця без матчів");
        Check(!players.DeleteAccount(temporary.Id) && playerRepo.GetById(temporary.Id) is null,
            "Повторне Delete повертає false; Read повертає null");

        Game draft = games.CreateGame(GameKind.Training, luffy.Id, zoro.Id);
        Check(!draft.IsFinished && games.ReadGameById(draft.Id).Id == draft.Id,
            "CreateGame зберігає незавершений матч в Repository");
        Check(games.ReadPlayerGamesByPlayerId(luffy.Id).Count == 1,
            "ReadPlayerGamesByPlayerId працює з ідентифікатором");
        games.UpdateGameNote(draft.Id, "Тренування команди");
        Check(games.ReadGameById(draft.Id).Note == "Тренування команди",
            "Update гри зберігає примітку через Repository");
        Check(games.DeleteGame(draft.Id), "Delete гри видаляє незавершений матч");
        Check(!games.DeleteGame(draft.Id) && gameRepo.GetById(draft.Id) is null,
            "Повторне Delete гри повертає false; Read повертає null");
        Check(games.ReadGames().Count == 1, "Видалення чернетки не змінює початкову гру");

        Expect<ArgumentOutOfRangeException>(() => players.CreateAccount((AccountKind)100, "Невідомий"),
            "Невідомий тип акаунта заборонений");
        Expect<ArgumentException>(() => players.CreateAccount(AccountKind.Standard, "   "),
            "Порожнє ім'я заборонене при створенні");
        Expect<ArgumentOutOfRangeException>(() => players.CreateAccount(AccountKind.Standard, "Тест", 0),
            "Початковий рейтинг 0 заборонено");
        Expect<KeyNotFoundException>(() => players.ReadAccountById(-1),
            "Service повідомляє про відсутнього гравця");
        Expect<KeyNotFoundException>(() => games.ReadGameById(-1),
            "Service повідомляє про відсутню гру");
        Expect<KeyNotFoundException>(() => games.ReadPlayerGamesByPlayerId(-1),
            "Запит матчів відсутнього гравця заборонено");

        Expect<ArgumentOutOfRangeException>(() => games.CreateGame(GameKind.Standard, luffy.Id, zoro.Id, -1),
            "Від'ємний рейтинг гри заборонено");
        Expect<ArgumentException>(() => games.CreateGame(GameKind.Standard, luffy.Id, luffy.Id, 10),
            "Гравець не може грати сам із собою");
        Expect<ArgumentException>(() => games.CreateGame(GameKind.Training, luffy.Id, zoro.Id, 3),
            "Тренувальна гра не може мати ставки");
        Expect<ArgumentException>(() => games.CreateGame(GameKind.Training, luffy.Id, zoro.Id, 0, luffy.Id),
            "Тренувальна гра не має рейтингового гравця");
        Expect<ArgumentException>(() => games.CreateGame(GameKind.Standard, luffy.Id, zoro.Id, 10, luffy.Id),
            "Стандартна гра не має окремого рейтингового гравця");
        Expect<ArgumentException>(() => games.CreateGame(GameKind.OneSided, luffy.Id, zoro.Id, 10),
            "Одностороння гра потребує ID рейтингового учасника");
        Expect<ArgumentException>(() => games.CreateGame(GameKind.OneSided, luffy.Id, zoro.Id, 10, sanji.Id),
            "Одностороння гра не може вказати стороннього рейтингового гравця");
        Expect<ArgumentOutOfRangeException>(() => games.CreateGame((GameKind)100, luffy.Id, zoro.Id, 10),
            "Невідомий тип гри заборонено");
        Expect<KeyNotFoundException>(() => games.CreateGame(GameKind.Standard, luffy.Id, -55, 10),
            "Не можна створити матч із відсутнім гравцем");
        Check(games.ReadGames().Count == 1, "Помилкові CreateGame не залишають записів у сховищі");
        Expect<InvalidOperationException>(() => games.DeleteGame(seeded.Id),
            "Видалення завершеного матчу не допускається");
        Expect<InvalidOperationException>(() => players.DeleteAccount(seeded.FirstPlayer.Id),
            "Не можна видалити гравця, історія якого залежить від збережених матчів");
    }

    private static void CheckServiceBusinessRules()
    {
        DbContext db = new DbContext(false);
        IPlayerRepository playerRepo = new PlayerRepository(db);
        IGameRepository gameRepo = new GameRepository(db);
        IPlayerService players = new PlayerService(playerRepo);
        IGameService games = new GameService(gameRepo, playerRepo);

        GameAccount luffy = players.CreateAccount(AccountKind.Streak, "Монкі Д. Луффі");
        GameAccount zoro = players.CreateAccount(AccountKind.Protected, "Ророноа Зоро");
        GameAccount sanji = players.CreateAccount(AccountKind.Standard, "Санджі");
        Check(games.ReadGames().Count == 0, "DbContext(false) створює порожню тестову базу");

        Game match1 = games.CreateGame(GameKind.Standard, luffy.Id, zoro.Id, 20);
        Check(!match1.IsFinished && luffy.CurrentRating == 100 && zoro.GamesCount == 0,
            "Створення матчу не змінює рейтинг до запису результату");
        Expect<ArgumentException>(() => games.FinishGame(match1.Id, sanji.Id),
            "Не можна оголосити переможцем стороннього гравця");
        Check(!match1.HasAnyResult && luffy.GamesCount == 0,
            "Невірний результат не змінює базу чи історію");

        games.FinishGame(match1.Id, luffy.Id);
        Check(match1.IsFinished && match1.FirstPlayerWon == true,
            "FinishGame записує переможця в Game з DbContext");
        Check(luffy.CurrentRating == 120 && zoro.CurrentRating == 90,
            "Звичайна перемога +20, захищена поразка -10");
        Check(luffy.GamesCount == 1 && zoro.GamesCount == 1,
            "Обидва гравці мають спільний матч у своїй історії");
        Check(ReferenceEquals(games.ReadGameById(match1.Id), match1),
            "Repository зберігає саме оновлений екземпляр матчу");
        Expect<InvalidOperationException>(() => games.FinishGame(match1.Id, zoro.Id),
            "Завершений матч не можна зіграти вдруге");

        Play(games, GameKind.Standard, luffy, sanji, luffy, 20);
        Play(games, GameKind.Standard, luffy, zoro, luffy, 20);
        Check(luffy.CurrentRating == 170 && luffy.ConsecutiveRatedWins == 3,
            "Третя перемога Луффі дає бонус +10");
        Play(games, GameKind.Training, luffy, sanji, sanji);
        Check(luffy.CurrentRating == 170 && luffy.ConsecutiveRatedWins == 3,
            "Тренувальна поразка не змінює рейтинг і серію перемог");
        Play(games, GameKind.OneSided, zoro, sanji, zoro, 40, zoro);
        Check(zoro.CurrentRating == 120 && sanji.CurrentRating == 80,
            "Односторонній матч змінює лише рейтинг обраного гравця");
        Play(games, GameKind.Standard, zoro, sanji, sanji, 400);
        Check(zoro.CurrentRating == 1 && sanji.CurrentRating == 480,
            "Рейтинг не падає нижче 1 навіть при великій поразці");
        Play(games, GameKind.OneSided, luffy, zoro, zoro, 50, luffy);
        Play(games, GameKind.Standard, luffy, zoro, zoro, 20);
        Check(luffy.CurrentRating == 100 && zoro.CurrentRating == 21 && sanji.CurrentRating == 480,
            "Усі 8 матчів з ЛР №2 дають ті самі фінальні рейтинги");
        Check(luffy.GamesCount == 6 && zoro.GamesCount == 6 && sanji.GamesCount == 4,
            "Лічильники ігор з ЛР №2 збереглися");
        Check(games.ReadGames().Count == 8 && games.ReadGames().All(g => g.IsFinished),
            "У сховищі збережені всі 8 матчів і їхні результати");
        Check(games.ReadPlayerGamesByPlayerId(luffy.Id).Count == 6 &&
              games.ReadPlayerGamesByPlayerId(sanji.Id).Count == 4,
            "Запит історії за ID фільтрує матчі правильно");
        Check(games.ReadGames().Select(g => g.Id).Distinct().Count() == 8,
            "ID усіх збережених Game унікальні");

        games.UpdateGameNote(match1.Id, "Перша дуель Луффі та Зоро");
        Check(games.ReadGameById(match1.Id).Note == "Перша дуель Луффі та Зоро",
            "Update примітки не видаляє результат завершеної гри");
        games.UpdateGameNote(match1.Id, null);
        Check(games.ReadGameById(match1.Id).Note is null,
            "Примітку гри дозволено очистити");
        Expect<ArgumentException>(() => games.UpdateGameNote(match1.Id, new string('x', 201)),
            "Надто довгу примітку заборонено");
        Expect<InvalidOperationException>(() => games.DeleteGame(match1.Id),
            "CRUD не дозволяє порушити цілісність зіграної історії");
        Expect<InvalidOperationException>(() => players.DeleteAccount(luffy.Id),
            "Гравець зі збереженими іграми не видаляється");
        Expect<InvalidOperationException>(() => gameRepo.Create(match1),
            "Неможливо додати той самий Game у репозиторій двічі");

        using (StringWriter capture = new StringWriter())
        {
            System.IO.TextWriter oldOutput = Console.Out;
            try
            {
                Console.SetOut(capture);
                luffy.GetStats();
            }
            finally
            {
                Console.SetOut(oldOutput);
            }
            string output = capture.ToString();
            Check(output.Contains("Гра №1") &&
                  output.Contains($"ID: {match1.Id}") &&
                  output.Contains("Суперник: Ророноа Зоро") &&
                  output.Contains("Рейтинг гри: 20") && output.Contains("Перемога"),
                "GetStats виводить індекс, ID, суперника, результат і рейтинг");
        }
    }

    private static void CheckErrorHandlingAndAtomicity()
    {
        DbContext db = new DbContext(false);
        IPlayerRepository playerRepo = new PlayerRepository(db);
        IGameRepository gameRepo = new GameRepository(db);
        IPlayerService players = new PlayerService(playerRepo);
        IGameService games = new GameService(gameRepo, playerRepo);

        GameAccount protectedAccount = players.CreateAccount(AccountKind.Protected, "Захищений", 100);
        GameAccount ordinary = players.CreateAccount(AccountKind.Standard, "Звичайний", 100);
        Game oddMatch = Play(games, GameKind.Standard, ordinary, protectedAccount, ordinary, 21);
        Check(protectedAccount.CurrentRating == 89 && ordinary.CurrentRating == 121,
            "Захищений акаунт округлює половину 21 до 11");

        GameAccount maxAccount = players.CreateAccount(AccountKind.Standard, "Максимум", int.MaxValue);
        Game overflowGame = games.CreateGame(GameKind.Standard, maxAccount.Id, ordinary.Id, 1);
        Expect<OverflowException>(() => games.FinishGame(overflowGame.Id, maxAccount.Id),
            "Переповнення рейтингу виявляється до зміни даних");
        Check(!overflowGame.HasAnyResult && maxAccount.GamesCount == 0 &&
              ordinary.GamesCount == 1 && maxAccount.CurrentRating == int.MaxValue,
            "Після помилки обидві історії та рейтинг залишаються незмінними");
        games.FinishGame(overflowGame.Id, ordinary.Id);
        Check(overflowGame.IsFinished && maxAccount.CurrentRating == int.MaxValue - 1,
            "Після невдалої спроби матч можна коректно завершити");

        GameAccount outsider = new StandardAccount("Незареєстрований", 100);
        Game invalid = GameFactory.CreateStandardGame(protectedAccount, outsider, 5);
        Expect<InvalidOperationException>(() => gameRepo.Create(invalid),
            "GameRepository не дозволяє гру з незареєстрованим учасником");

        Game zero = Play(games, GameKind.Standard, protectedAccount, ordinary,
            protectedAccount, 0);
        Check(zero.IsFinished && protectedAccount.CurrentRating == 89,
            "Нульова ставка зберігає матч і не змінює рейтинг");

        Expect<ArgumentNullException>(() => protectedAccount.WinGame(null!),
            "WinGame(Game) не приймає null");
        Expect<ArgumentNullException>(() => protectedAccount.LoseGame(null!),
            "LoseGame(Game) не приймає null");
        Expect<ArgumentNullException>(() => new GameService(null!, playerRepo),
            "GameService вимагає IGameRepository");
        Expect<ArgumentNullException>(() => new PlayerService(null!),
            "PlayerService вимагає IPlayerRepository");

        GameAccount other = players.CreateAccount(AccountKind.Standard, "Інший");
        Game unregisteredGame = GameFactory.CreateStandardGame(other, outsider, 5);
        Expect<ArgumentException>(() => protectedAccount.WinGame(unregisteredGame),
            "Сторонній гравець не може змінити результат гри");
        Check(oddMatch.IsFinished, "Помилкові виклики не руйнують раніше записані результати");
    }

    private static Game Play(IGameService service, GameKind kind,
        GameAccount first, GameAccount second, GameAccount winner,
        int rating = 0, GameAccount? ratedPlayer = null)
    {
        Game game = service.CreateGame(kind, first.Id, second.Id, rating, ratedPlayer?.Id);
        service.FinishGame(game.Id, winner.Id);
        return game;
    }

    private static void Check(bool condition, string description)
    {
        if (!condition)
            throw new Exception("ПОМИЛКА: " + description);
        _passed++;
        Console.WriteLine("[OK] " + description);
    }

    private static void Expect<TException>(Action action, string description)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            Check(true, description);
            return;
        }
        throw new Exception("ПОМИЛКА: " + description);
    }
}
