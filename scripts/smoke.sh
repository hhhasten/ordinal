#!/usr/bin/env bash
set -euo pipefail

BASE_URL="${BASE_URL:-http://localhost:5000}"
STAMP=$(date +%s)
EMAIL="smoke+$STAMP@example.com"
EMAIL_UPPER=$(echo "$EMAIL" | tr '[:lower:]' '[:upper:]')
USERNAME="smoke_$STAMP"
PASSWORD="Password123"

ASPNETCORE_URLS="$BASE_URL" \
  dotnet run --project Backend/Ordinal.Api --no-build --no-launch-profile &
API_PID=$!
trap 'kill "$API_PID" 2>/dev/null || true; pkill -f Ordinal.Api 2>/dev/null || true' EXIT

for _ in $(seq 1 30); do
  if curl -sf "$BASE_URL/health" > /dev/null; then
    break
  fi
  sleep 1
done

curl -sf "$BASE_URL/health"

curl -sf -X POST "$BASE_URL/api/auth/register" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL\",\"username\":\"$USERNAME\",\"password\":\"$PASSWORD\"}" > /dev/null

TOKEN=$(curl -sf -X POST "$BASE_URL/api/auth/login" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL_UPPER\",\"password\":\"$PASSWORD\"}" | jq -r .token)
test -n "$TOKEN"
test "$TOKEN" != "null"

DUP_STATUS=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/api/auth/register" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL_UPPER\",\"username\":\"${USERNAME}_2\",\"password\":\"Password123\"}")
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

ISSUE_ETAG=$(curl -sf -D - -o /dev/null "$BASE_URL/api/issues/$ISSUE_ID" \
  -H "Authorization: Bearer $TOKEN" | tr -d '\r' | awk -F': ' 'tolower($1) == "etag" { print $2 }')
test -n "$ISSUE_ETAG"

MOVE_WITHOUT_ETAG=$(curl -s -o /dev/null -w '%{http_code}' -X PATCH "$BASE_URL/api/issues/$ISSUE_ID/status" \
  -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"newStatus":"InProgress"}')
test "$MOVE_WITHOUT_ETAG" = "428"

curl -sf -X PATCH "$BASE_URL/api/issues/$ISSUE_ID/status" \
  -H "Authorization: Bearer $TOKEN" \
  -H "If-Match: $ISSUE_ETAG" \
  -H 'Content-Type: application/json' \
  -d '{"newStatus":"InProgress"}' \
  | jq -e '.status == "InProgress"'

STALE_MOVE=$(curl -s -o /dev/null -w '%{http_code}' -X PATCH "$BASE_URL/api/issues/$ISSUE_ID/status" \
  -H "Authorization: Bearer $TOKEN" \
  -H "If-Match: $ISSUE_ETAG" \
  -H 'Content-Type: application/json' \
  -d '{"newStatus":"Done"}')
test "$STALE_MOVE" = "412"

UNAUTH_STATUS=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/api/boards")
test "$UNAUTH_STATUS" = "401"

CORS_ORIGIN="http://localhost:5173"

SIMPLE_HEADERS=$(curl -s -D - -o /dev/null "$BASE_URL/health" -H "Origin: $CORS_ORIGIN" | tr -d '\r')
echo "$SIMPLE_HEADERS" | grep -qi "^access-control-allow-origin: $CORS_ORIGIN$"

PREFLIGHT_HEADERS=$(curl -s -D - -o /dev/null -X OPTIONS "$BASE_URL/api/boards" \
  -H "Origin: $CORS_ORIGIN" \
  -H 'Access-Control-Request-Method: GET' | tr -d '\r')
echo "$PREFLIGHT_HEADERS" | grep -qi "^access-control-allow-origin: $CORS_ORIGIN$"

FOREIGN_HEADERS=$(curl -s -D - -o /dev/null "$BASE_URL/health" -H "Origin: http://evil.example" | tr -d '\r')
if echo "$FOREIGN_HEADERS" | grep -qi "^access-control-allow-origin:"; then
  echo "CORS is too permissive: a foreign origin was allowed"
  exit 1
fi

echo "Smoke test passed"