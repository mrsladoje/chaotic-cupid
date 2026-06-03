# Haotični Kupidon — convenience targets.
# `make server` and `make client` each play a ~2s animated cupid splash, then
# run the app with the right .NET environment (dotnet lives in ~/.dotnet here).

PROJECT_DIR := /Users/admin/Projects/snus2
DOTNET_ENV  := export PATH="$$HOME/.dotnet:$$PATH" DOTNET_ROOT="$$HOME/.dotnet"

.DEFAULT_GOAL := help
.PHONY: server client build test help

server: ## Run the server (cupid sends every 10s, demo-friendly)
	@bash $(PROJECT_DIR)/scripts/cupid.sh SERVER
	@$(DOTNET_ENV); \
	cd $(PROJECT_DIR); \
	Cupid__IntervalSeconds=10 dotnet run --project src/Server

client: ## Run a player client (one per terminal)
	@bash $(PROJECT_DIR)/scripts/cupid.sh CLIENT
	@$(DOTNET_ENV); \
	cd $(PROJECT_DIR); \
	dotnet run --project src/Client

build: ## Build the whole solution
	@$(DOTNET_ENV); cd $(PROJECT_DIR); dotnet build ChaoticCupid.sln

test: ## Run the test suite
	@$(DOTNET_ENV); cd $(PROJECT_DIR); dotnet test ChaoticCupid.sln

help: ## Show this help
	@grep -E '^[a-z]+:.*?## .*$$' $(MAKEFILE_LIST) | \
	awk 'BEGIN{FS=":.*?## "}{printf "  \033[96mmake %-8s\033[0m %s\n", $$1, $$2}'
