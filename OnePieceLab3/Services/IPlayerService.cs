using OnePieceLab3;
using System.Collections.Generic;

namespace OnePieceLab3.Services;

// Бізнес-операції над гравцями, без знання про DbContext.
public interface IPlayerService
{
    GameAccount CreateAccount(AccountKind kind, string userName, int initialRating = 100);
    IReadOnlyList<GameAccount> ReadAccounts();
    GameAccount ReadAccountById(long id);
    void RenameAccount(long id, string newName);
    bool DeleteAccount(long id);
}
