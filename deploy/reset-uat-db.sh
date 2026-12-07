#!/usr/bin/env bash
# Reset the UAT database (EP-Release-Pipeline/ST-03, RP-D19): stop the UAT stack, delete the UAT
# database volume, start the stack again. The app's migrations recreate and seed the tables.
# Run by Robert on the VM:  sudo /opt/c1x-uat/reset-uat-db.sh
#
# Guard: it only ever touches the volume c1x-uat_uat-pgdata, and only if Docker says that volume
# belongs to the compose project c1x-uat. It never names, lists or removes any other volume, so
# production's database can't be hit, even by a typo. It asks for typed confirmation.
set -euo pipefail

PROJECT="c1x-uat"
DIR="/opt/c1x-uat"
COMPOSE_FILE="docker-compose.uat.yml"
VOLUME="${PROJECT}_uat-pgdata"

cd "$DIR"

owner="$(docker volume inspect --format '{{ index .Labels "com.docker.compose.project" }}' "$VOLUME" 2>/dev/null || true)"
if [ "$owner" != "$PROJECT" ]; then
  echo "Refusing: volume $VOLUME does not exist or does not belong to compose project $PROJECT (owner: '${owner:-none}')." >&2
  exit 1
fi

echo "This deletes ALL data in the UAT database (volume $VOLUME) and reseeds it from migrations."
echo "Production (/opt/c1x) is not touched."
read -r -p "Type 'reset c1x-uat' to continue: " answer
if [ "$answer" != "reset c1x-uat" ]; then
  echo "Cancelled; nothing changed."
  exit 1
fi

docker compose -p "$PROJECT" -f "$COMPOSE_FILE" down          # stops and removes UAT containers only
docker volume rm "$VOLUME"
docker compose -p "$PROJECT" -f "$COMPOSE_FILE" up -d
echo "UAT database reset. Check: docker compose -p $PROJECT -f $COMPOSE_FILE ps"
