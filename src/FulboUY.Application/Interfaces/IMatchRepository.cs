using FulboUY.Domain.Entities;

namespace FulboUY.Application.Interfaces;

public interface IMatchRepository
{
    Task<Match?> GetByIdAsync(Guid id);
    Task<Match?> GetByIdWithParticipantsAsync(Guid id);
    /// <summary>All the matches, or only those this user organizes or plays.</summary>
    Task<IEnumerable<Match>> GetAllAsync(Guid? visibleTo = null);
    Task<Match> CreateAsync(Match match);
    Task<Match> UpdateAsync(Match match);

    /// <summary>Runs the action in a transaction that no other sign-up for the same match can enter.</summary>
    Task<T> ExecuteLockedAsync<T>(Guid matchId, Func<Task<T>> action);
}
