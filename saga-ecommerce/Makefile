.PHONY: build restore test up down logs migrate clean order-happy order-fail-inventory

SOLUTION = src/SagaEcommerce.sln
API_URL ?= http://localhost:5000

restore:
	dotnet restore $(SOLUTION)

build: restore
	dotnet build $(SOLUTION) -c Release

test: build
	dotnet test tests/SagaEcommerce.Tests/SagaEcommerce.Tests.csproj -c Release --no-build

up:
	docker compose up --build -d

down:
	docker compose down

logs:
	docker compose logs -f

migrate:
	@echo "Database schemas are created via EnsureCreated on service startup."

clean:
	dotnet clean $(SOLUTION)
	docker compose down -v

order-happy:
	curl -s -X POST $(API_URL)/api/orders \
		-H "Content-Type: application/json" \
		-d '{"customerEmail":"demo@example.com","productSku":"LAPTOP-001","quantity":1,"unitPrice":1299.99,"shippingAddress":"Calle 123, Bogota"}' | jq .

order-fail-inventory:
	SIMULATE_INVENTORY_FAILURE=true docker compose up -d --build inventory-service
	@echo "Inventory failure simulation enabled. Place an order with: make order-happy"
