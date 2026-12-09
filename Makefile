.PHONY: up down db test web env

env:
	@./scripts/ensure-local-env.sh

up: env
	docker compose up --build

down:
	docker compose down -v

db: env
	docker compose up -d sql

test:
	dotnet test StsServiceDesk.sln

web:
	npm ci --prefix src/web
	npm test --prefix src/web
	npm run build --prefix src/web
