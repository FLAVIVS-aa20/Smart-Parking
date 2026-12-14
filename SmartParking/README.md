# Mini Smart Parking Management System (.NET 9 + Blazor WASM + SQLite)

## Run Locally (.NET 9 SDK)
```bash
dotnet run --project SmartParking.Server
```
Open `http://localhost:5000` (or the URL printed in the console). SQLite (`SmartParking.Server/data/smartparking.db`) and 10 initial parking slots (`A1`–`A5`, `B1`–`B5`) are created automatically on startup.

## Run with Docker Compose
```bash
cd SmartParking.Server
docker compose up --build
```
Open `http://localhost:8080`. Data persists in the `smartparking_data` Docker volume.

## Deploy to Docker Desktop Kubernetes
1. Build the local image:
   ```bash
   docker build -t smartparking-app:latest -f SmartParking.Server/Dockerfile .
   ```
2. Apply the Kubernetes manifests:
   ```bash
   kubectl apply -f k8s/
   ```
3. Open `http://localhost` (Docker Desktop `LoadBalancer` service).
