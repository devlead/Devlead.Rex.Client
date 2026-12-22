# An isolated .NET SDK with a Rex server

[Containerfile](Containerfile) builds a Linux container with the .NET SDK, able to publish with Native AOT, and a Rex server. Use it to try the client, or anything else, against a clean server that has nothing to do with the one on your machine. Reach it from this machine over a port published to the loopback, or from anywhere on your tailnet.

The image starts from `mcr.microsoft.com/dotnet/sdk:11.0-resolute-aot` and installs Rex with its install script. The script checks the release archive's SHA-256. The server runs as the image's non-root `app` user, with its state in the `/var/lib/rex` volume.

## Build

With wslc, podman or docker, which take the same arguments here:

```
podman build -t rex-dotnet -f container/Containerfile container
```

`--build-arg REX_CHANNEL=stable` installs the stable release instead of the preview.

## Run on this machine

```
podman run -d --name rex-dotnet -p 127.0.0.1:7297:7297 -v rex-dotnet-state:/var/lib/rex rex-dotnet
podman exec rex-dotnet cat /var/lib/rex/block
```

The second command prints the block ID of the shell in the container's `dotnet` session. Then point the client, or the `rex` CLI, at the container:

```
REX_SERVER=http://127.0.0.1:7297
REX_BLOCK=block:…
```

> [!WARNING]
> The container's plain HTTP listener runs with `--allow-anonymous`: anyone who can reach it has full access, including running commands in the container. Always publish it to `127.0.0.1` as above, never to `0.0.0.0` or a bare port. For the same reason the client connects over `http://` to loopback addresses only.

From the repository root, `dotnet cake.cs --target=Container-Test` builds the image, runs it on a free loopback port, runs the live tests against it, and removes it again.

## Run on a tailnet

The server's built-in Tailscale joins the tailnet as a device of its own, inside the server process. It needs no tailscaled, no `/dev/net/tun` and no extra capabilities. The tailnet needs MagicDNS and HTTPS certificates turned on.

First, in the Tailscale admin console:

1. Give the container a tag to run under, and let your tailnet members reach it. Add this to the access controls:
   ```json
   "tagOwners": { "tag:rex-test": ["autogroup:admin"] },
   ```
   Add a rule that lets members reach `tag:rex-test` on port 443, as `acls` or as `grants`.
2. Generate an auth key with **Tags** on and `tag:rex-test` selected. **Reusable** is off: one container is one device. **Ephemeral** is off if you keep the state volume to rejoin later, and on for a throwaway container, so the device leaves the tailnet once it goes offline. If the tailnet approves devices, also turn on **Pre-approved**, so the container joins without anyone approving it.

```
TS_AUTHKEY=tskey-auth-… podman run -d --name rex-dotnet-ts \
  -e REX_MODE=tailscale -e TS_AUTHKEY -e REX_TAILSCALE_ALLOW_MEMBERS=1 \
  -v rex-dotnet-ts-state:/var/lib/rex rex-dotnet
```

`-e TS_AUTHKEY` without a value passes the variable on from your shell, so the key stays out of your shell history. The entrypoint gives the key to `rex server run` on standard input (`--tailscale-auth-key-file -`). It clears the key from the environment, so neither the server nor any shell it starts sees it, and it never writes the key to disk.

The engine still records the key in the container's configuration, where `podman inspect` shows it. The login is kept in the state volume, so once the device has joined, remove the container and run it again with the same volume and without `TS_AUTHKEY`. It rejoins from the saved login, and the key is no longer recorded anywhere.

With podman, a secret keeps the key out of the container's configuration from the start. In PowerShell, which doesn't echo the key:

```powershell
Read-Host -AsSecureString "Tailscale auth key" |
  ConvertFrom-SecureString -AsPlainText |
  podman secret create rex-tskey -
podman run -d --name rex-dotnet-ts --secret rex-tskey,type=env,target=TS_AUTHKEY `
  -e REX_MODE=tailscale -e REX_TAILSCALE_ALLOW_MEMBERS=1 `
  -v rex-dotnet-ts-state:/var/lib/rex rex-dotnet
```

Once the device has joined, `podman secret rm rex-tskey`.

The device gets the key's tag, so it belongs to no user. `REX_TAILSCALE_ALLOW_MEMBERS=1` lets in the tailnet members your access controls allow, and the server knows each caller by their tailnet identity. Leave `REX_TAILSCALE_TAG` unset with a tagged key: a node may only ask for tags its key carries, so asking for another stops it with "requested tags … are invalid or not permitted". Use `REX_TAILSCALE_TAG` only with an untagged key whose user owns the tag.

A tagged device's node key doesn't expire, so remove the device in the admin console when you're done with it.

Then, from any machine on the tailnet:

```
rex hosts add rex-dotnet https://rex-dotnet.<your-tailnet>.ts.net
rex -S rex-dotnet ls
```

`podman logs rex-dotnet-ts` shows `rex server status` once the server is up, including its tailnet name. Without a key or a saved login, the server waits for an interactive sign-in, and `podman exec rex-dotnet-ts rex server status` shows the link.

## Settings

| Variable | Default | |
|---|---|---|
| `REX_MODE` | `local` | `local`: plain HTTP for the loopback. `tailscale`: the tailnet only. `both`: both. |
| `REX_HTTP_PORT` | `7297` | The container port of the plain HTTP listener. |
| `TS_AUTHKEY` | | A Tailscale auth key, needed until the state volume holds a login. |
| `REX_TAILSCALE_HOSTNAME` | `rex-dotnet` | The device's name on the tailnet. |
| `REX_TAILSCALE_TAG` | | A tag for the device to ask for, such as `tag:rex-test`, with an untagged key whose user owns the tag. It also lets in the tailnet members your access controls allow, since a tagged device has no owner. With a tagged key, leave it unset. |
| `REX_TAILSCALE_ALLOW_MEMBERS` | `0` | `1` lets in the tailnet members your access controls allow. Needed with a tagged key. |
| `REX_TAILSCALE_CONTROL_URL` | | Another control server, such as Headscale. |
| `REX_SESSION` | `dotnet` | The session to open at start, reused after a restart. Empty opens none. |

Arguments after the image name are passed on to `rex server run`, such as `--log-level debug`.

`podman stop` stops the server cleanly, so it saves its sessions to the state volume, and a restart restores them.
