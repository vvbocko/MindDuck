@echo off
cd /d "%~dp0.."
:loop
docker compose exec -T db psql -U mindduck -d mindduck -c "SELECT e.event_id AS nr, p.name AS gracz, e.event AS ruch FROM match_events e JOIN players p ON p.id = e.actor_player_id ORDER BY e.event_id DESC LIMIT 8" > "%TEMP%\mindduck-events.txt"
cls
type "%TEMP%\mindduck-events.txt"
timeout /t 2 /nobreak >nul
goto loop