using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FulboUY.Infrastructure.Repositories;

internal static class DuplicateRows
{
    /// <summary>
    /// Saves, and reports a row that breaks a unique index as the rule it breaks. The services check
    /// first, but two requests at the same time can both pass that check.
    /// </summary>
    public static async Task SaveUniqueAsync(this DbContext context, string messageWhenDuplicate)
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new InvalidOperationException(messageWhenDuplicate);
        }
    }
}
