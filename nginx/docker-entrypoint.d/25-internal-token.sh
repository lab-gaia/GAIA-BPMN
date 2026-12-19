#!/bin/sh
set -eu

TOKEN="${INTERNAL_BLOCK_TOKEN:-}"
printf 'proxy_set_header X-Internal-Token "%s";\n' "$TOKEN" > /etc/nginx/internal_token.inc
