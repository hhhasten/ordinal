#!/usr/bin/env bash
set -euo pipefail

BASE_URL="${BASE_URL:-http://localhost:5000}"
EMAIL="smoke@example.com"
PASSWORD="Password123"

ASPNETCORE_URLS="$BASE_URL" \
  dotnet run --project Backend/TaskTrackerApp.Api --no-build --no-launch-profile &
API_PID=$!
trap 'kill "$API_PID" 2>/dev/null || true; pkill -f TaskTrackerApp.Api 2>/dev/null || true' EXIT

for _ in $(seq 1 30); do
  if curl -sf "$BASE_URL/health" > /dev/null; then
    break
  fi
  sleep 1
done

curl -sf "$BASE_URL/health"

curl -sf -X POST "$BASE_URL/api/auth/register" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL\",\"username\":\"smoke\",\"password\":\"$PASSWORD\"}" > /dev/null

TOKEN=$(curl -sf -X POST "$BASE_URL/api/auth/login" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"SMOKE@EXAMPLE.COM\",\"password\":\"$PASSWORD\"}" | jq -r .token)
test -n "$TOKEN"
test "$TOKEN" != "null"

DUP_STATUS=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/api/auth/register" \
  -H 'Content-Type: application/json' \
  -d '{"email":"SMOKE@EXAMPLE.COM","username":"smoke2","password":"Password123"}')
test "$DUP_STATUS" = "409"

BOARD_ID=$(curl -sf -X POST "$BASE_URL/api/boards" \
  -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"title":"Smoke Board"}' | jq -r .id)
test "$BOARD_ID" != "null"

curl -sf "$BASE_URL/api/boards" -H "Authorization: Bearer $TOKEN" \
  | jq -e '.[0].title == "Smoke Board"'

ISSUE_ID=$(curl -sf -X POST "$BASE_URL/api/issues" \
  -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d "{\"title\":\"Smoke Issue\",\"description\":\"created by smoke test\",\"boardId\":$BOARD_ID,\"status\":\"ToDo\"}" | jq -r .id)
test "$ISSUE_ID" != "null"

curl -sf -X PATCH "$BASE_URL/api/issues/$ISSUE_ID/status" \
  -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"newStatus":"InProgress","prevOrder":null,"nextOrder":null}' \
  | jq -e '.status == "InProgress"'

UNAUTH_STATUS=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/api/boards")
test "$UNAUTH_STATUS" = "401"

echo "Smoke test passed"