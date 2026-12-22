# multiplayer-card-game
A University group project - 2D Unity multiplayer card game

## Running the server with Docker Compose

Set `POSTGRES_PASSWORD` and `DB_BIND_IP` in the `.env` file next to `docker-compose.yml`. The database port defaults to `5433`; the server is available at `http://localhost:5000`. To serve a Unity WebGL build, copy its files into `MindDuckServer/src/MindDuck.Server/wwwroot`.

When using Tailscale Funnel, set `FUNNEL_ORIGIN` in `.env` to the exact public origin printed by `tailscale funnel`, for example `https://device.tailnet.ts.net`. This origin is added to the server's CORS allowlist.

Start the server and its database with:

```bash
docker compose up --build server
```

## Running the server on Linux


```bash
read -rsp "PostgreSQL password: " DB_PASSWORD
printf '\n'
export ConnectionStrings__MindDuck="Host=localhost;Port=5433;Database=mindduck;Username=mindduck;Password=${DB_PASSWORD}"
unset DB_PASSWORD
dotnet run --project MindDuckServer/src/MindDuck.Server/MindDuck.Server.csproj
```

This requires the .NET 11 SDK and the Compose PostgreSQL service reachable at `localhost:5433`.

## Ubuntu deployment with Docker and Tailscale Funnel

Required `.env` values:

```dotenv
POSTGRES_PASSWORD=replace-with-a-secret
DB_BIND_IP=127.0.0.1
DB_PORT=5433
SERVER_BIND_IP=127.0.0.1
SERVER_PORT=5000
```

`FUNNEL_ORIGIN` is detected automatically by `scripts/deploy.sh` from Tailscale and should not be set manually.

Enable Docker and Tailscale services, start the application, and install automatic startup:

```bash
chmod +x scripts/deploy.sh
./scripts/deploy.sh
./scripts/deploy.sh --install-systemd
```

The systemd unit runs the deployment script after Docker and Tailscale start. Docker services use `restart: unless-stopped`, and Tailscale Funnel is reapplied in background mode. Verify automatic startup:

```bash
sudo reboot
```

After the VM or computer comes back:

```bash
systemctl status mindduck.service
docker compose ps
tailscale funnel status
curl --fail http://127.0.0.1:5000/health/db
```

The public URL is shown by `tailscale funnel status` and is typically `https://<machine>.<tailnet>.ts.net`.
