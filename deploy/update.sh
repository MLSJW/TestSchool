#!/usr/bin/env bash
set -euo pipefail

cd -- "$(dirname -- "$0")"
if [[ $EUID -ne 0 || ! -f backend/TestSchool || ! -f frontend/index.html || ! -s migrations.sql ]]; then
    echo 'Run as root from the extracted SchoolTest release.' >&2
    exit 1
fi

backup_dir=$(mktemp -d /root/schooltest-backup.XXXXXX)
runuser -u postgres -- pg_dump -Fc -d schooltest > "$backup_dir/schooltest.dump"
printf 'Database backup: %s\n' "$backup_dir/schooltest.dump"

runuser -u postgres -- env PGOPTIONS='-c role=schooltest' psql -X -v ON_ERROR_STOP=1 -d schooltest < migrations.sql

systemctl stop schooltest
cp -a --no-preserve=ownership --remove-destination backend/. /opt/schooltest/backend/
cp -a --no-preserve=ownership --remove-destination frontend/. /opt/schooltest/frontend/
chmod 0755 /opt/schooltest/backend/TestSchool
systemctl start schooltest

curl --noproxy '*' -fsS --retry 5 --retry-connrefused --retry-delay 2 \
    -H 'X-Forwarded-Proto: https' http://127.0.0.1:5010/api/auth/csrf -o /dev/null
echo 'SchoolTest updated.'
