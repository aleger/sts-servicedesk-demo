.PHONY: up down db test web

up:
	docker compose up --build

down:
	docker compose down -v

db:
	docker compose up -d sql

test:
	dotnet test StsServiceDesk.sln

web:
	npm ci --prefix src/web
	npm test --prefix src/web
	npm run build --prefix src/web
