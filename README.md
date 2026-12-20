# BootcampCLTNoviembre

API REST de productos en .NET 10, con Clean Architecture y CQRS, PostgreSQL y logs estructurados en Seq. Corre con Docker Compose, se despliega en Kubernetes (Minikube) con Helm y tiene un pipeline de GitHub Actions.

## Índice

1. [Arquitectura](#1-arquitectura)
2. [API](#2-api)
3. [Configuración](#3-configuración)
4. [Ejecución](#4-ejecución)
5. [Kubernetes](#5-kubernetes)
6. [Observabilidad](#6-observabilidad)
7. [CI/CD](#7-cicd)
8. [Estructura del repositorio](#8-estructura-del-repositorio)

---

## 1. Arquitectura

### 1.1 Stack

- **Aplicación:** .NET 10, Minimal API, OpenAPI y Scalar
- **Diseño:** Clean Architecture, CQRS con un mediador propio y FluentValidation
- **Datos:** PostgreSQL 17 y EF Core
- **Observabilidad:** Serilog y Seq
- **Contenedores:** Docker multistage
- **Orquestación:** Kubernetes (Minikube) y Helm
- **Entrega:** GitHub Actions

### 1.2 Capas

```mermaid
flowchart LR
    Api --> Application
    Api --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

- **Domain:** la entidad `Product` con sus reglas, y los contratos `IProductRepository` e `IUnitOfWork`. No depende de ninguna otra capa.
- **Application:** casos de uso. Los comandos escriben y las consultas leen. La validación y el log se aplican con behaviors del mediador.
- **Infrastructure:** EF Core, PostgreSQL, migraciones, el repositorio y las consultas de lectura.
- **Api:** endpoints, manejo de errores, límite por IP y Serilog.

### 1.3 Recorrido de una solicitud

1. El endpoint recibe la solicitud y arma el comando o la consulta.
2. `ISender` busca el handler y lo ejecuta dentro de los behaviors.
3. `LoggingBehavior` registra cuánto tardó y `ValidationBehavior` corre los validadores de FluentValidation.
4. El handler usa el dominio y el repositorio. Los comandos guardan con `IUnitOfWork` y las consultas leen sin seguimiento de cambios.
5. Si algo falla, `GlobalExceptionHandler` responde con `ProblemDetails`.

---

## 2. API

Las rutas están versionadas bajo `/api/v1/products`. La documentación interactiva está en `/scalar` y el contrato en `/openapi/v1.json`.

### 2.1 Endpoints

- `GET /api/v1/products`: lista con búsqueda por nombre y paginación (`search`, `page`, `pageSize`). Responde 200 o 400.
- `GET /api/v1/products/{id}`: obtiene un producto. Responde 200, 400 o 404.
- `POST /api/v1/products`: crea un producto. Responde 201, 400, 409 o 422.
- `PUT /api/v1/products/{id}`: actualiza un producto. Responde 200, 400, 404, 409 o 422.
- `DELETE /api/v1/products/{id}`: elimina un producto. Responde 204, 400 o 404.

El archivo `src/BootcampCLTNoviembre.Api/BootcampCLTNoviembre.Api.http` tiene un ejemplo de cada uno.

### 2.2 Reglas

- El nombre es obligatorio, de hasta 150 caracteres y único. No distingue mayúsculas ni espacios al principio o al final.
- La descripción es opcional, de hasta 500 caracteres.
- El precio tiene que ser mayor o igual a cero, con dos decimales como máximo (`numeric(18,2)`).
- El stock es un entero mayor o igual a cero.
- Se guardan la fecha de creación y la de la última modificación.

### 2.3 Manejo de errores

Todo error se devuelve como `ProblemDetails`, con `traceId` y sin detalles internos.

- **400:** datos inválidos. Incluye `errors` con el detalle por campo.
- **404:** el producto no existe.
- **409:** ya existe un producto con ese nombre.
- **422:** se viola una regla de negocio, por ejemplo un precio o stock negativos.
- **429:** se superó el límite por IP.
- **503:** PostgreSQL no está disponible.
- **500:** error inesperado.

### 2.4 Límite por IP

Cada IP puede hacer 100 lecturas y 30 escrituras por minuto. Los valores se cambian con variables de entorno.

---

## 3. Configuración

La API se configura solo con variables de entorno. En Kubernetes las aportan el ConfigMap y el Secret.

### 3.1 Base de datos

- `POSTGRES_HOST` y `POSTGRES_PORT`: servidor (por defecto `localhost:5432`)
- `POSTGRES_DB` y `POSTGRES_USER`: base y usuario
- `POSTGRES_PASSWORD`: clave, obligatoria
- `APPLY_MIGRATIONS`: `true` para aplicar las migraciones al arrancar

### 3.2 Seq

- `SEQ_SERVER_URL`: si no está, los logs van solo a la consola
- `SEQ_API_KEY`: opcional

### 3.3 Límite por IP

- `RATE_LIMIT_READS`, `RATE_LIMIT_WRITES` y `RATE_LIMIT_WINDOW_SECONDS`

---

## 4. Ejecución

### 4.1 Requisitos

.NET 10 SDK, Docker, Minikube, kubectl y Helm.

### 4.2 Docker Compose

Copiar `.env.example` como `.env` y completar las claves. Después:

```bash
docker compose up -d --build
```

- API: <http://localhost:8080/scalar>
- Seq: <http://localhost:5341>, usuario `admin` y la clave de `SEQ_ADMIN_PASSWORD`. Seq pide cambiarla en el primer ingreso.
- PostgreSQL: `localhost:5433`

`docker compose down` detiene todo y los datos quedan en los volúmenes.

### 4.3 Desarrollo local

Con la base y Seq del compose levantados:

```bash
docker compose up -d db seq
dotnet run --project src/BootcampCLTNoviembre.Api
```

Antes hay que definir `POSTGRES_PASSWORD` con la misma clave del `.env`. El resto de las variables está en `launchSettings.json`. La API queda en <http://localhost:5280/scalar>.

### 4.4 Migraciones

```bash
dotnet tool restore
dotnet ef migrations add NombreDeLaMigracion --project src/BootcampCLTNoviembre.Infrastructure --startup-project src/BootcampCLTNoviembre.Api --output-dir Persistence/Migrations
```

Con `APPLY_MIGRATIONS=true` la API las aplica sola al arrancar.

---

## 5. Kubernetes

### 5.1 Con Helm

```bash
minikube start
docker build -t bootcamp-api:latest .
minikube image load bootcamp-api:latest
helm install bootcamp helm/bootcamp-api -n bootcamp --create-namespace \
  --set secret.postgresPassword=<clave> \
  --set secret.seqAdminPassword=<clave>
kubectl -n bootcamp port-forward svc/bootcamp-api 8080:80
```

El chart instala:

- **API:** Deployment con 2 réplicas, Service, sondas de inicio, readiness y liveness
- **PostgreSQL:** StatefulSet con su volumen
- **Seq:** Deployment con volumen y Service
- **ConfigMap** con la configuración y **Secret** con las claves

Las claves no están en `values.yaml`: se pasan con `--set` al instalar.

### 5.2 Sin Helm

La carpeta `k8s/` tiene los mismos recursos como manifiestos sueltos:

```bash
kubectl apply -f k8s/namespace.yaml
kubectl -n bootcamp create secret generic products-api-secret \
  --from-literal=POSTGRES_PASSWORD=<clave> \
  --from-literal=SEQ_ADMIN_PASSWORD=<clave>
kubectl apply -f k8s/
```

Se despliega con kubectl o con Helm, no con los dos en el mismo namespace.

### 5.3 Seguridad de los pods

La API corre sin root, no puede escalar privilegios, no tiene capabilities de Linux y su sistema de archivos es de solo lectura, salvo `/tmp`.

### 5.4 Escalado y rollback

```bash
helm upgrade bootcamp helm/bootcamp-api -n bootcamp --reuse-values --set replicaCount=3
helm history bootcamp -n bootcamp
helm rollback bootcamp 1 -n bootcamp
```

---

## 6. Observabilidad

### 6.1 Logs estructurados

La API escribe con Serilog en la consola y, si está `SEQ_SERVER_URL`, también en Seq.

Cada solicitud genera un evento como `HTTP POST /api/v1/products respondió 409 en 26.5 ms`, con estas propiedades: `RequestMethod`, `RequestPath`, `StatusCode`, `Elapsed`, `TraceId`, `ClientIp`, `ProductId`, `ErrorDetail`, `Application`, `MachineName` y `EnvironmentName`. En Kubernetes, `MachineName` es el nombre del pod.

### 6.2 Niveles

- **Information:** operaciones correctas y eventos de negocio (producto creado, actualizado o eliminado)
- **Warning:** errores del cliente (400, 404, 409, 422, 429)
- **Error:** 500 y 503, con la excepción

Las sondas `/health` que responden bien no se registran.

### 6.3 Seq

En Kubernetes:

```bash
kubectl -n bootcamp port-forward svc/bootcamp-seq 8081:80
```

Algunos filtros útiles: `StatusCode >= 400`, `ProductId = 5` y `@Level = 'Error'`.

---

## 7. CI/CD

El workflow está en `.github/workflows/ci-cd.yml`.

- **build:** restore y build de la solución
- **helm:** `helm lint` y render del chart
- **docker:** build de la imagen
- **deploy:** en cada push a `master` levanta un Minikube en el runner, instala el chart y prueba la API
- **publish:** al crear un tag `vX.Y.Z`, publica la imagen en Docker Hub

Para publicar hacen falta los secrets `DOCKERHUB_USERNAME` y `DOCKERHUB_TOKEN` en el repositorio.

```bash
git tag v1.0.0
git push origin v1.0.0
```

---

## 8. Estructura del repositorio

```text
.github/workflows/   CI/CD
helm/bootcamp-api/   chart de Helm
k8s/                 manifiestos de Kubernetes
src/                 Api, Application, Domain e Infrastructure
Dockerfile           imagen multistage
docker-compose.yml   API, PostgreSQL y Seq
```
