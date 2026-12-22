# Adds players to a match of the E2E database. Until the invite link exists, the API only lets
# the organizer and an Admin join.
param([Parameter(Mandatory)][guid]$MatchId, [Parameter(Mandatory)][string]$Emails)
$ErrorActionPreference = 'Stop'

$connection = [System.Data.SqlClient.SqlConnection]::new($env:E2E_CONNECTION_STRING)
$connection.Open()
try {
    foreach ($email in $Emails.Split(',')) {
        $command = $connection.CreateCommand()
        $command.CommandText = @'
INSERT INTO MatchParticipants (Id, MatchId, PlayerProfileId, TeamNumber, HasPaid, JoinedAt)
SELECT NEWID(), @match, p.Id, 0, 0, SYSUTCDATETIME()
FROM PlayerProfiles p JOIN Users u ON u.Id = p.UserId
WHERE u.Email = @email
'@
        [void]$command.Parameters.AddWithValue('@match', $MatchId)
        [void]$command.Parameters.AddWithValue('@email', $email)
        if ($command.ExecuteNonQuery() -ne 1) { throw 'Expected to add exactly one participant.' }
    }
}
finally { $connection.Dispose() }
