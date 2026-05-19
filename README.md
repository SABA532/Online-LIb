# Online Library - Microservices

## Quick Start
```bash
docker-compose up --build
```

## Services
- **API Gateway**: http://localhost:5000
- **Catalog Service**: http://localhost:5001/swagger
- **Booking Service**: http://localhost:5002/swagger
- **Identity Service**: http://localhost:5003/swagger

## Architecture
- Clean Architecture (Domain / Application / Infrastructure / API)
- RabbitMQ for async messaging
- Redis for caching
- PostgreSQL for persistence
- JWT authentication
- YARP API Gateway
