# Gives the Admin role to a user of the E2E database. The API has no endpoint for this.
param([Parameter(Mandatory)][string]$Email)
$ErrorActionPreference = 'Stop'

$connection = [System.Data.SqlClient.SqlConnection]::new($env:E2E_CONNECTION_STRING)
$connection.Open()
try {
    $command = $connection.CreateCommand()
    $command.CommandText = 'UPDATE Users SET Role = @role WHERE Email = @email'
    [void]$command.Parameters.AddWithValue('@role', 0) # UserRole.Admin
    [void]$command.Parameters.AddWithValue('@email', $Email)
    if ($command.ExecuteNonQuery() -ne 1) { throw 'Expected to update exactly one user.' }
}
finally { $connection.Dispose() }
