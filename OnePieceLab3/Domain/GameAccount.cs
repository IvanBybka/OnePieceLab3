using System;
using System.Collections.Generic;
using System.Threading;

namespace OnePieceLab3;

// Базовий GameAccount із ЛР №2. Додано лише ID та редагування імені для CRUD.
public abstract class GameAccount
{
    private static long _lastId;
    private readonly List<GameRecord> _history = new();

    public long Id { get; }
    public string UserName { get; private set; }
    public int CurrentRating { get; private set; }
    public int GamesCount => _history.Count;
    public int ConsecutiveRatedWins { get; private set; }
    public abstract string AccountType { get; }

    protected GameAccount(string userName, int initialRating = 100)
    {
        if (string.IsNullOrWhiteSpace(userName))
            throw new ArgumentException("Ім'я гравця не може бути порожнім.", nameof(userName));
        if (initialRating < 1)
            throw new ArgumentOutOfRangeException(nameof(initialRating),
                "Початковий рейтинг має бути не меншим за 1.");

        Id = Interlocked.Increment(ref _lastId);
        UserName = userName.Trim();
        CurrentRating = initialRating;
    }

    public void Rename(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            throw new ArgumentException("Ім'я гравця не може бути порожнім.", nameof(newName));
        UserName = newName.Trim();
    }

    // Наслідники ЛР №2 як і раніше перевизначають формулу розрахунку.
    protected abstract int CalculateRatingChange(Game game, bool isWin);

    public void WinGame(Game game) => CompleteGame(game, true);
    public void LoseGame(Game game) => CompleteGame(game, false);

    // Попередня перевірка двох результатів дозволяє сервісу уникнути часткового запису.
    internal void ValidateNextResult(Game game, bool isWin)
    {
        if (game is null)
            throw new ArgumentNullException(nameof(game));

        int playedRating = game.GetRating(this); // перевіряє участь у матчі
        foreach (GameRecord previous in _history)
        {
            if (ReferenceEquals(previous.Game, game))
                throw new InvalidOperationException("Цю гру вже внесено в історію гравця.");
        }

        int change = CalculateRatingChange(game, isWin);
        if (playedRating == 0 && change != 0)
            throw new InvalidOperationException("Гра з нульовим рейтингом не змінює бали.");

        _ = Math.Max(1, checked(CurrentRating + change));
        if (playedRating > 0 && isWin && ConsecutiveRatedWins == int.MaxValue)
            throw new OverflowException("Лічильник перемог переповнений.");
    }

    private void CompleteGame(Game game, bool isWin)
    {
        ValidateNextResult(game, isWin);
        int playedRating = game.GetRating(this);
        int change = CalculateRatingChange(game, isWin);
        int newRating = Math.Max(1, checked(CurrentRating + change));
        GameRecord record = new GameRecord(game, isWin, playedRating,
            newRating - CurrentRating, GamesCount + 1);

        game.RegisterResult(this, isWin);
        _history.Add(record);
        CurrentRating = newRating;

        // Тренувальні матчі не переривають рейтингову серію.
        if (playedRating > 0)
            ConsecutiveRatedWins = isWin ? checked(ConsecutiveRatedWins + 1) : 0;
    }

    public void GetStats() => GetStats(true);

    public void GetStats(bool showHistory)
    {
        Console.WriteLine($"\n--- {UserName} ({AccountType}) | ID: {Id} ---");
        Console.WriteLine($"Рейтинг: {CurrentRating}; Кількість ігор: {GamesCount}");
        if (!showHistory)
            return;
        if (_history.Count == 0)
        {
            Console.WriteLine("Історія ігор порожня.");
            return;
        }

        foreach (GameRecord record in _history)
        {
            string result = record.IsWin ? "Перемога" : "Поразка";
            string signedChange = record.RatingChange > 0
                ? $"+{record.RatingChange}" : record.RatingChange.ToString();
            Console.WriteLine(
                $"Гра №{record.Index} | ID: {record.Game.Id} | " +
                $"Тип: {record.Game.GameType} | " +
                $"Суперник: {record.Game.GetOpponent(this).UserName} | " +
                $"{result} | Рейтинг гри: {record.PlayedRating} | " +
                $"Зміна рейтингу: {signedChange}");
        }
    }
}
