# Operations

## Migrations and backup

Apply SQL migrations in numeric order (`0001` through the current version,
including `0007_security_access_logs.sql`) from a deployment job. Do not run
destructive schema changes automatically from the API. Take a PostgreSQL
backup and a copy/snapshot of the storage volume before applying an
organizational migration.

Both `deploy/compose.yaml` and `docker-compose-coolify.yml` use the custom
PostgreSQL image and run the idempotent `deploy/postgres/ensure.sql` through
the database entrypoint. Rebuilding/recreating the database container applies
new schema changes without removing the PostgreSQL volume. Do not use
`docker compose down -v`, because it deletes the persisted database.

The database and the storage volume must be backed up together. Restoring only
one of them can leave diagram or attachment metadata without its object.

## Limits and monitoring

- BPMN imports are limited to 10 MiB.
- Attachments are limited to 25 MiB and are checked against an allowlist of
  extension/MIME pairs.
- Process and organization listing endpoints cap a response at 100 records
  per request.
- Upload, removal, and process transfer emit structured logs with identifiers
  and sizes, never file contents or physical object keys.

Operational checks should reconcile `element_attachments.ObjectKey` with the
storage directory, monitor storage volume usage, and alert on repeated cleanup
failures. Retention and deletion of potentially personal attachment content
must be approved by the data controller before production rollout.

`login_attempts` and `blocked_ips` grow with login traffic and nginx denylist
hits. There is no automatic purge; schedule retention reviews with the data
controller before deleting rows.

## Coolify nginx, FireHOL, and internal ingest

Coolify fronts the API with nginx. The image bakes FireHOL plus
`nginx/denylist.geo`. Updating either list requires rebuilding and
redeploying the **nginx** service (not only the API). Until that rebuild,
new FireHOL ranges and manual denylist entries are not enforced.

Set `INTERNAL_BLOCK_TOKEN` in the Coolify environment for **api** and
**nginx** (see `.env.example`). nginx mirrors blocked requests to
`POST /api/v1/internal/ip-bloqueado` with `X-Internal-Token`. If the token
is empty or mismatched, the API returns 403 and the Admin blocked-IP list
will not receive those hits. Public access to `/api/v1/internal/` is
blocked at nginx (404). Local/Electron without nginx still logs login
attempts using the direct connection IP.

The API trusts `X-Forwarded-For` / `X-Real-IP` from private proxy ranges so
lockout and access logs record the client IP behind Coolify.
