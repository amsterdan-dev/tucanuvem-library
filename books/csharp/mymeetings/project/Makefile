.PHONY: dev test-web observe

dev:
	docker compose -f docker-compose.yml -f compose.dev.yaml up --build --watch --force-recreate

test-web:
	./scripts/test-web.sh

observe:
	docker compose -f docker-compose.yml -f compose.observability.yaml up -d --build
