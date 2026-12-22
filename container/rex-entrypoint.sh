#!/bin/sh
# Starts a Rex server in the container, reachable as REX_MODE says, opens a session with a shell in it, and writes
# that shell's block ID to $REX_STATE_DIR/block. Arguments are passed on to rex server run.
#
#   REX_MODE                     local (default), tailscale or both
#   REX_HTTP_PORT                local: the plain HTTP port, 7297 by default. Anyone who reaches it gets full
#                                access, so publish it to 127.0.0.1 only.
#   TS_AUTHKEY                   tailscale: a Tailscale auth key, needed until the state volume holds a login.
#                                It goes to rex on standard input and is kept out of every program's environment.
#   REX_TAILSCALE_HOSTNAME       tailscale: the device name, rex-dotnet by default
#   REX_TAILSCALE_TAG            tailscale: advertise this tag (tag:name). A tagged device has no owner, so this
#                                also lets in the tailnet members your ACLs allow.
#   REX_TAILSCALE_ALLOW_MEMBERS  tailscale: 1 lets in the tailnet members your ACLs allow
#   REX_TAILSCALE_CONTROL_URL    tailscale: another control server, such as Headscale
#   REX_SESSION                  the session to open, dotnet by default. Empty opens none.
set -eu

state="${REX_STATE_DIR:-/var/lib/rex}"
mode="${REX_MODE:-local}"
port="${REX_HTTP_PORT:-7297}"
session_label="${REX_SESSION-dotnet}"

log() {
    printf 'rex-entrypoint: %s\n' "$*" >&2
}

case "$mode" in
    local | tailscale | both) ;;
    *)
        log "REX_MODE is \"$mode\"; use local, tailscale or both."
        exit 2
        ;;
esac

set -- --listen "unix://$state/server.sock" --state-dir "$state" "$@"

if [ "$mode" != tailscale ]; then
    set -- "$@" --extra-listen "0.0.0.0:$port" --allow-anonymous
fi

# The key reaches rex on standard input only; the server and every shell it starts run without it.
key="${TS_AUTHKEY:-}"
unset TS_AUTHKEY
if [ "$mode" != local ]; then
    set -- "$@" --tailscale --tailscale-hostname "${REX_TAILSCALE_HOSTNAME:-rex-dotnet}"
    if [ -n "${REX_TAILSCALE_TAG:-}" ]; then
        set -- "$@" --tailscale-advertise-tag "$REX_TAILSCALE_TAG" --tailscale-allow-tailnet-members
    elif [ "${REX_TAILSCALE_ALLOW_MEMBERS:-0}" = 1 ]; then
        set -- "$@" --tailscale-allow-tailnet-members
    fi

    if [ -n "${REX_TAILSCALE_CONTROL_URL:-}" ]; then
        set -- "$@" --tailscale-control-url "$REX_TAILSCALE_CONTROL_URL"
    fi

    if [ -n "$key" ]; then
        set -- "$@" --tailscale-auth-key-file -
    else
        log "No TS_AUTHKEY. Unless $state holds a Tailscale login, the server waits for a sign-in;"
        log "its link is in 'rex server status'."
    fi
fi

rm -f "$state/block"
log "rex server run $*"
if [ -n "$key" ] && [ "$mode" != local ]; then
    printf '%s\n' "$key" | rex server run "$@" &
else
    rex server run "$@" </dev/null &
fi
server=$!
key=

# wslc, podman and docker stop send TERM: stop the server so it saves its sessions.
trap 'rex server stop >/dev/null 2>&1 || kill "$server" 2>/dev/null' TERM INT

tries=0
until rex server status --json >/dev/null 2>&1; do
    tries=$((tries + 1))
    if [ "$tries" -gt 100 ] || ! kill -0 "$server" 2>/dev/null; then
        log "The Rex server did not start."
        exit 1
    fi
    sleep 0.2
done

if [ -n "$session_label" ]; then
    # Reuse the session a restored state already has, so restarts don't pile up sessions.
    session=$(cat "$state/session" 2>/dev/null || true)
    if [ -z "$session" ] || ! rex block ls -s "$session" >/dev/null 2>&1; then
        session=$(rex new "$session_label")
        printf '%s\n' "$session" > "$state/session"
    fi

    # The session's first block, read from JSON without jq or python, which the image lacks.
    block=$(rex block ls -s "$session" --json | tr -d ' \r\n' \
        | grep -o '"block_id":"block:[^"]*"' | head -n 1 | cut -d '"' -f 4)
    if [ -z "$block" ]; then
        log "Session $session has no block."
        exit 1
    fi

    printf '%s\n' "$block" > "$state/block"
    log "REX_SESSION_ID=$session"
    log "REX_BLOCK=$block"
fi

if [ "$mode" != local ]; then
    rex server status >&2 || true
fi

log "Ready."
wait "$server" || true
wait "$server" 2>/dev/null || true
