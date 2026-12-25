#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 1 || ! -t 0 || ! -t 1 ]]; then
    echo 'Run from an interactive terminal: bash reset-teacher-password.sh /path/to/TestSchool.dll' >&2
    exit 1
fi

reset_dll=$(realpath -e -- "$1")
reset_dir=$(mktemp -d /opt/schooltest/reset.XXXXXX)
trap 'rm -rf -- "$reset_dir"' EXIT

cp -a /opt/schooltest/backend/. "$reset_dir/"
install -m 0644 "$reset_dll" "$reset_dir/TestSchool.dll"

set -a
source /etc/schooltest/schooltest.env
set +a

cd "$reset_dir"
./TestSchool --reset-teacher-password
