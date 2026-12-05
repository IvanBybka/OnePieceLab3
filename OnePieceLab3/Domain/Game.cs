using System;
using System.Threading;

namespace OnePieceLab3;

// Базовий абстрактний клас ЛР №2 залишився. Game одночасно є моделлю гри в DbContext.
public abstract class Game
{
    private static long _lastId;
    private bool? _firstPlayerWon;
    private bool? _secondPlayerWon;

    public long Id { get; }
    public GameAccount FirstPlayer { get; }
    public GameAccount SecondPlayer { get; }
    public int BaseRating { get; }
    public abstract string GameType { get; }
    public string? Note { get; private set; }

    public bool IsFinished => _firstPlayerWon.HasValue && _secondPlayerWon.HasValue;
    public bool HasAnyResult => _firstPlayerWon.HasValue || _secondPlayerWon.HasValue;
    public bool? FirstPlayerWon => _firstPlayerWon;

    protected Game(GameAccount firstPlayer, GameAccount secondPlayer, int baseRating)
    {
        FirstPlayer = firstPlayer ?? throw new ArgumentNullException(nameof(firstPlayer));
        SecondPlayer = secondPlayer ?? throw new ArgumentNullException(nameof(secondPlayer));
        if (ReferenceEquals(firstPlayer, secondPlayer))
            throw new ArgumentException("Гравець не може грати сам проти себе.");
        if (baseRating < 0)
            throw new ArgumentOutOfRangeException(nameof(baseRating),
                "Рейтинг гри не може бути від'ємним.");

        BaseRating = baseRating;
        Id = Interlocked.Increment(ref _lastId);
    }

    // Поліморфізм типів ігор з ЛР №2 збережено.
    public abstract int GetRating(GameAccount player);

    protected void ValidatePlayer(GameAccount player)
    {
        if (player is null)
            throw new ArgumentNullException(nameof(player));
        if (!ReferenceEquals(player, FirstPlayer) && !ReferenceEquals(player, SecondPlayer))
            throw new ArgumentException("Гравець не бере участі в цій грі.", nameof(player));
    }

    public GameAccount GetOpponent(GameAccount player)
    {
        ValidatePlayer(player);
        return ReferenceEquals(player, FirstPlayer) ? SecondPlayer : FirstPlayer;
    }

    // Поле, яке можна оновити через Update у Repository / Service.
    public void UpdateNote(string? note)
    {
        if (note is not null && note.Length > 200)
            throw new ArgumentException("Примітка не може бути довшою за 200 символів.", nameof(note));
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    internal void RegisterResult(GameAccount player, bool isWin)
    {
        ValidatePlayer(player);
        bool isFirst = ReferenceEquals(player, FirstPlayer);
        bool? ownResult = isFirst ? _firstPlayerWon : _secondPlayerWon;
        bool? otherResult = isFirst ? _secondPlayerWon : _firstPlayerWon;

        if (ownResult.HasValue)
            throw new InvalidOperationException("Результат цього гравця вже записаний.");
        if (otherResult.HasValue && otherResult.Value == isWin)
            throw new InvalidOperationException("Не може бути двох перемог або двох поразок в одному матчі.");

        if (isFirst)
            _firstPlayerWon = isWin;
        else
            _secondPlayerWon = isWin;
    }
}
