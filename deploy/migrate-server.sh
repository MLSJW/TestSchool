#!/usr/bin/env bash
set -euo pipefail
umask 077

if [[ $EUID -ne 0 ]]; then
    echo 'Run this script as root.' >&2
    exit 1
fi

backup() (
    output=$(realpath -m -- "${1:-/root/schooltest-portable-$(date +%F-%H%M%S).tar.gz}")
    if [[ -e $output ]]; then
        echo 'The destination archive already exists.' >&2
        exit 1
    fi

    script=$(realpath -- "${BASH_SOURCE[0]}")
    stage=$(mktemp -d)
    temporary_archive=
    stopped=false
    cleanup() {
        if [[ $stopped == true ]]; then
            systemctl start schooltest || echo 'SchoolTest did not restart. Check systemctl status schooltest.' >&2
        fi
        if [[ -n $temporary_archive ]]; then rm -f -- "$temporary_archive"; fi
        rm -rf -- "$stage"
    }
    trap cleanup EXIT

    caddy adapt --config /etc/caddy/Caddyfile --adapter caddyfile > "$stage/caddy.json"
    python3 - "$stage/caddy.json" > "$stage/tls-files" <<'PY'
import json
import os
import sys

with open(sys.argv[1]) as config:
    loaders = (
        json.load(config)
            .get("apps", {})
            .get("tls", {})
            .get("certificates", {})
    )
paths = set()
for entry in loaders.get("load_files", []):
    for name in ("certificate", "key"):
        path = entry[name]
        if not os.path.isabs(path) or not os.path.isfile(path):
            raise SystemExit("A configured Caddy TLS file has no readable absolute path.")
        paths.update((path, os.path.realpath(path)))
for path in sorted(paths):
    if not path.startswith(("/etc/caddy/", "/var/lib/caddy/")):
        sys.stdout.buffer.write(os.fsencode(path.lstrip("/")) + b"\0")
PY

    paths=(opt/schooltest/backend opt/schooltest/frontend etc/schooltest
        var/lib/schooltest etc/caddy var/lib/caddy etc/systemd/system/schooltest.service)
    for drop_in in etc/systemd/system/schooltest.service.d etc/systemd/system/caddy.service.d; do
        if [[ -d /$drop_in ]]; then paths+=("$drop_in"); fi
    done
    while IFS= read -r -d '' path; do paths+=("$path"); done < "$stage/tls-files"

    runuser -u postgres -- psql -X -At -v ON_ERROR_STOP=1 -d postgres -c 'SHOW server_version_num' > "$stage/postgres-version"
    uname -m > "$stage/architecture"
    temporary_archive=$(mktemp -- "${output}.XXXXXX")
    cp -- "$script" "$stage/restore.sh"

    if systemctl is-active --quiet schooltest; then
        stopped=true
        systemctl stop schooltest
    fi
    runuser -u postgres -- pg_dump -Fc -d schooltest > "$stage/schooltest.dump"
    runuser -u postgres -- psql -X -At -v ON_ERROR_STOP=1 -d postgres > "$stage/schooltest-role.sql" <<'SQL'
SELECT format('CREATE ROLE %I LOGIN PASSWORD %L;', rolname, rolpassword)
FROM pg_authid
WHERE rolname = 'schooltest' AND rolcanlogin AND rolpassword IS NOT NULL;
SQL
    [[ -s $stage/schooltest-role.sql ]]
    tar -cf "$stage/server-files.tar" -C / "${paths[@]}"
    if [[ $stopped == true ]]; then
        systemctl start schooltest
        stopped=false
    fi

    pg_restore --list "$stage/schooltest.dump" > /dev/null
    tar -czf "$temporary_archive" -C "$stage" restore.sh server-files.tar schooltest.dump schooltest-role.sql postgres-version architecture
    mv -T --no-clobber -- "$temporary_archive" "$output"
    if [[ -e $temporary_archive ]]; then
        echo 'The destination archive already exists.' >&2
        exit 1
    fi
    echo "Backup: $output"
)

restore() (
    cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
    [[ -s schooltest.dump && -s schooltest-role.sql && -s server-files.tar && -s postgres-version && -s architecture ]]
    . /etc/os-release
    if [[ ${ID:-} != ubuntu || ${VERSION_ID:-} != 24.04 || $(uname -m) != "$(cat architecture)" ]]; then
        echo 'Use a clean Ubuntu 24.04 server with the same CPU architecture.' >&2
        exit 1
    fi
    if [[ -e /opt/schooltest || -e /etc/schooltest || -e /etc/systemd/system/schooltest.service ]]; then
        echo 'SchoolTest already exists on this server. Use a clean server.' >&2
        exit 1
    fi

    apt-get update
    apt-get install -y --no-install-recommends postgresql caddy libicu74 libssl3t64 \
        curl ca-certificates libgcc-s1 libstdc++6 zlib1g libgssapi-krb5-2
    systemctl enable --now postgresql

    version=$(runuser -u postgres -- psql -X -At -v ON_ERROR_STOP=1 -d postgres -c 'SHOW server_version_num')
    if (( version / 10000 < $(cat postgres-version) / 10000 )); then
        echo 'The installed PostgreSQL major version is older than the source version.' >&2
        exit 1
    fi
    conflicts=$(runuser -u postgres -- psql -X -At -v ON_ERROR_STOP=1 -d postgres -c \
        "SELECT EXISTS(SELECT 1 FROM pg_roles WHERE rolname='schooltest') OR EXISTS(SELECT 1 FROM pg_database WHERE datname='schooltest')")
    if [[ $conflicts != f ]]; then
        echo 'A SchoolTest database or role already exists. Use a clean server.' >&2
        exit 1
    fi
    pg_restore --list schooltest.dump > /dev/null
    if ! id schooltest >/dev/null 2>&1; then
        useradd --system --home-dir /var/lib/schooltest --shell /usr/sbin/nologin schooltest
    fi
    systemctl stop caddy
    tar -xf server-files.tar -C / --same-owner
    runuser -u caddy -- caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
    runuser -u postgres -- psql -X -v ON_ERROR_STOP=1 -d postgres < schooltest-role.sql
    runuser -u postgres -- createdb --owner=schooltest schooltest
    runuser -u postgres -- pg_restore --single-transaction --exit-on-error --no-owner --role=schooltest --dbname=schooltest < schooltest.dump

    systemctl daemon-reload
    systemctl enable --now schooltest caddy
    curl --noproxy '*' -fsS --retry 5 --retry-connrefused --retry-delay 2 \
        -H 'X-Forwarded-Proto: https' http://127.0.0.1:5010/api/auth/csrf -o /dev/null
    echo 'SchoolTest restored.'
)

case "${1:-}" in
    backup) backup "${2:-}" ;;
    restore) restore ;;
    *) echo 'Usage: migrate-server.sh backup [output.tar.gz] | restore.sh restore' >&2; exit 1 ;;
esac
