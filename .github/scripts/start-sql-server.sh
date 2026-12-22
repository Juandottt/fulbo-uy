#!/usr/bin/env bash
# Starts a disposable SQL Server and stores its connection string in the given variable
# for the next steps of the job. The tests choose their own database name.
set -euo pipefail
variable="$1"

password="Aa1-$(openssl rand -hex 24)"
echo "::add-mask::$password"
docker run -d --name sql -p 1433:1433 \
  -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD="$password" \
  mcr.microsoft.com/mssql/server:2022-latest

for _ in $(seq 60); do
  # Without -q on purpose: with pipefail, closing the pipe early would hide the match.
  if docker logs sql 2>&1 | grep "Recovery is complete" > /dev/null; then
    echo "$variable=Server=localhost;User Id=sa;Password=$password;TrustServerCertificate=True" >> "$GITHUB_ENV"
    exit 0
  fi
  sleep 2
done
docker logs sql
exit 1
