#!/usr/bin/env bash
set -euo pipefail

domain=${1:-}
teacher=${2:-teacher}
if [[ $EUID -ne 0 || ! $domain =~ ^[a-zA-Z0-9-]+\.duckdns\.org$ || ! $teacher =~ ^[a-zA-Z0-9._-]+$ ]]; then
    echo "Usage as root: bash install.sh your-name.duckdns.org [teacher-login]" >&2
    exit 1
fi

cd -- "$(dirname -- "$0")"
[[ -f backend/TestSchool && -f frontend/index.html && -s migrations.sql ]]
. /etc/os-release
case "${ID:-}" in
    debian|ubuntu) ;;
    *) echo "This installer supports Debian and Ubuntu with systemd." >&2; exit 1 ;;
esac
command -v systemctl >/dev/null

apt-get update
icu_package=$(apt-cache search '^libicu[0-9]+$' | sort -V | tail -n 1 | awk '{print $1}')
if [[ -z $icu_package ]]; then echo "Could not find the ICU runtime package." >&2; exit 1; fi
ssl_package=libssl3
if apt-cache show libssl3t64 >/dev/null 2>&1; then ssl_package=libssl3t64; fi
apt-get install -y --no-install-recommends postgresql caddy openssl curl ca-certificates \
    libgcc-s1 libstdc++6 zlib1g libgssapi-krb5-2 "$icu_package" "$ssl_package"
systemctl enable --now postgresql

if ! id schooltest >/dev/null 2>&1; then
    useradd --system --home-dir /var/lib/schooltest --shell /usr/sbin/nologin schooltest
fi
install -d -m 0700 /etc/schooltest
install -d -m 0750 -o schooltest -g schooltest /var/lib/schooltest /var/lib/schooltest/puzzles
install -d -m 0755 /opt/schooltest/backend /opt/schooltest/frontend

env_file=/etc/schooltest/schooltest.env
if [[ ! -f $env_file ]]; then
    conflicts=$(runuser -u postgres -- psql -X -v ON_ERROR_STOP=1 -At -d postgres -c \
        "SELECT EXISTS(SELECT 1 FROM pg_roles WHERE rolname='schooltest') OR EXISTS(SELECT 1 FROM pg_database WHERE datname='schooltest')")
    if [[ $conflicts != f ]]; then
        echo "An existing database or role named schooltest was found. Existing credentials are needed." >&2
        exit 1
    fi
    db_password=$(openssl rand -hex 24)
    teacher_password="Aa1-$(openssl rand -hex 12)"
    (
        umask 077
        cat > "$env_file" <<EOF
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5010
ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=5432;Database=schooltest;Username=schooltest;Password=$db_password;Maximum Pool Size=20'
PuzzleStorage__Path=/var/lib/schooltest/puzzles
SeedTeacher__Login=$teacher
SeedTeacher__Password=$teacher_password
EOF
    )
fi

. "$env_file"
db_password=${ConnectionStrings__DefaultConnection#*Password=}
db_password=${db_password%%;*}
if [[ ! $db_password =~ ^[a-f0-9]{48}$ ]]; then
    echo "Unexpected database password format in $env_file." >&2
    exit 1
fi
runuser -u postgres -- psql -X -v ON_ERROR_STOP=1 -d postgres <<SQL
SELECT format('CREATE ROLE schooltest LOGIN PASSWORD %L', '$db_password')
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname='schooltest') \gexec
SELECT 'CREATE DATABASE schooltest OWNER schooltest'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname='schooltest') \gexec
SQL
PGPASSWORD="$db_password" psql -X -w -v ON_ERROR_STOP=1 -h 127.0.0.1 -U schooltest -d schooltest -f migrations.sql

cp -a --no-preserve=ownership --remove-destination backend/. /opt/schooltest/backend/
cp -a --no-preserve=ownership --remove-destination frontend/. /opt/schooltest/frontend/
chmod 0755 /opt/schooltest/backend/TestSchool

cat > /etc/systemd/system/schooltest.service <<'UNIT'
[Unit]
Description=SchoolTest
After=network.target postgresql.service
Wants=postgresql.service

[Service]
User=schooltest
Group=schooltest
WorkingDirectory=/opt/schooltest/backend
Environment=HOME=/var/lib/schooltest
EnvironmentFile=/etc/schooltest/schooltest.env
ExecStart=/opt/schooltest/backend/TestSchool
Restart=on-failure
RestartSec=3
NoNewPrivileges=true

[Install]
WantedBy=multi-user.target
UNIT
systemctl daemon-reload
systemctl enable schooltest
systemctl restart schooltest

site_file=/etc/caddy/schooltest.caddy
cat > "$site_file" <<EOF
$domain {
    encode gzip
    @api path /api /api/*
    handle @api {
        reverse_proxy 127.0.0.1:5010
    }
    handle {
        root * /opt/schooltest/frontend
        file_server
    }
}
EOF
caddy_file=/etc/caddy/Caddyfile
chmod 0644 "$site_file"
import_line='import /etc/caddy/schooltest.caddy'
candidate=$(mktemp)
trap 'rm -f -- "$candidate"' EXIT
cat "$caddy_file" > "$candidate"
if ! grep -Fxq "$import_line" "$candidate"; then
    printf '\n%s\n' "$import_line" >> "$candidate"
fi
caddy validate --config "$candidate" --adapter caddyfile
install -m 0644 "$candidate" "$caddy_file"
systemctl enable --now caddy
systemctl reload caddy

if ! curl --noproxy '*' -fsS --retry 5 --retry-connrefused --retry-delay 2 \
    -H 'X-Forwarded-Proto: https' http://127.0.0.1:5010/api/auth/csrf -o /dev/null; then
    journalctl -u schooltest -n 40 --no-pager
    exit 1
fi
printf '\nSchoolTest: https://%s\nTeacher login: %s\n' "$domain" "${SeedTeacher__Login:-ask the administrator}"
if [[ -n ${teacher_password:-} ]]; then
    printf 'Initial teacher password: %s\n' "$teacher_password"
fi
