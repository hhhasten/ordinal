# Ordinal
### My kanban board, where I implemented all of my skills in web development
Made for Kyiv National University, FiT, IPZ-13-7
___
# Stack
## Backend
- ASP. NET Core (WebApi)  ![aspnetcore](https://img.shields.io/badge/ASP%20.NET%20CORE-darkblue?logo=dotnet)
- Entity Framework Core  ![efcore](https://img.shields.io/badge/Entity%20Framework%20Core-darkblue?logo=dotnet)
- PostgreSQL  ![postgres](https://img.shields.io/badge/PostgreSQL-white?logo=postgresql)
## Frontend
- React (TypeScript)  ![react](https://img.shields.io/badge/React-lightyellow?logo=react) ![typescript](https://img.shields.io/badge/TypeScript-cyan?logo=typescript)
## Others
- Docker ![docker](https://img.shields.io/badge/Docker-lightblue?logo=docker)
___
# Setup
## How to setup an API using a Docker
### Prerequisites
- **OS: Linux** (Debian or Ubutnu recommended), macOS, Windows with WSL
- **Docker** 29.3+
- **Docker Compose** v5.1+
- **~2.0GB** of storage
- **.NET 10 SDK**, optional for local development
### Clone repository
```bash
git clone https://github.com/hhhasten/ordinal.git
cd ordinal/Backend
```
### Run docker compose
```
docker compose up -d --build
```
### Access to the API
- **API base url**: [http://localhost:5000](http://localhost:5000)
- **Scalar Documentation**: [http://localhost:5000/scalar](http://localhost:5000/scalar)
## Database configuration
- **Host**: localhost, port 5432
- **User/pass**: postgres/1234
- **Volume**: pgdata
___
...bla bla bla
