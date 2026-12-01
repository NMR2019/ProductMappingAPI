# ProductMapping API

API REST desarrollada con **.NET 10**, Entity Framework Core y SQLite para administrar la relación entre productos de plataformas de delivery y productos de un sistema POS.

## 1. Tecnologías utilizadas

- .NET 10
- ASP.NET Core Web API
- C#
- Entity Framework Core 10
- SQLite
- Swagger / OpenAPI
- xUnit
- Moq
- WebApplicationFactory
- Clean Architecture

## 2. Arquitectura del proyecto

La solución está organizada siguiendo los principios de Clean Architecture:


ProductMappingApi/
│
├── src/
│   ├── ProductMapping.Domain/
│   │   ├── Entities/
│   │   └── Enums/
│   │
│   ├── ProductMapping.Application/
│   │   ├── DTOs/
|   |   └── Exceptions/ 
│   │   ├── Interfaces/
│   │   └── Services/
│   │
│   ├── ProductMapping.Infrastructure/
│   │   ├── Persistence/
│   │   └── Repositories/
│   │
│   └── ProductMapping.Api/
│       ├── Controllers/
│       ├── Middleware/
│       ├── appsettings.json
│       └── Program.cs
│
├── tests/
│   └── ProductMapping.Tests/
|   └── Integration/
|   └── Services/
│
├── ProductMappingApi.http
├── ProductMappingApi.sln
├── README.md
└── RESPUESTAS.md

### Responsabilidades

- **Domain:** contiene las entidades y enumeraciones del dominio.
- **Application:** contiene los DTO, interfaces, excepciones y lógica de negocio.
- **Infrastructure:** implementa la persistencia con Entity Framework Core y SQLite.
- **Api:** expone los endpoints REST y administra las respuestas HTTP.
- **Tests:** contiene pruebas unitarias y de integración.

## 3. Reglas de negocio

- Los proveedores permitidos son UberEats, DoorDash y Grubhub.
- Cada mapeo relaciona una tienda, un proveedor, un producto externo y un producto POS.
- La combinación `StoreId + Provider + ExternalItemId` debe ser única.
- Un producto POS debe existir y estar activo para crear un mapeo.
- Los productos POS inactivos no pueden resolverse como productos válidos.
- Las fechas de creación se almacenan en UTC.
- Los valores de `Provider` se reciben y devuelven como texto.

## 4. Requisitos para ejecutar

- .NET SDK 10.
- Visual Studio Code o Visual Studio.
- Extensión REST Client para ejecutar los ejemplos del archivo `.http` (opcional).

## 5. Configuración y ejecución

Desde la raíz de la solución:

Ingresar a la carpeta:

cd ProductMappingApi

Restaurar dependencias:

dotnet restore

Compilar la solución:

dotnet build

Ejecutar las migraciones y levantar la API:

dotnet run --project src/ProductMapping.Api


La aplicación aplica las migraciones y carga los datos iniciales al iniciar.

En ambiente Development, Swagger está disponible en:


http://localhost:5021/swagger


La URL y el puerto pueden variar según la configuración local de ejecución.

## 6. Datos iniciales

La aplicación carga los siguientes productos POS:

| ID | Producto | Precio | Estado |
|---|---|---:|---|
| P-100 | Hamburguesa clásica | 6.50 | Activo |
| P-101 | Papas medianas | 2.75 | Activo |
| P-102 | Refresco mediano | 1.95 | Activo |
| P-103 | Combo familiar | 18.00 | Activo |
| P-104 | Ensalada de temporada | 5.25 | Inactivo |

También se carga un mapeo inicial para `STORE-1`, proveedor `UberEats`, producto externo `UE-OLD-9` y producto POS `P-104`.

## 7. Endpoints disponibles

### Crear un mapeo

`POST /api/v1/product-mappings`

Ejemplo:

```json
{
  "storeId": "STORE-2",
  "provider": "UberEats",
  "externalItemId": "UE-NEW-001",
  "posProductId": "P-100"
}
```

Respuesta esperada: `201 Created`.

### Consultar un mapeo por ID

`GET /api/v1/product-mappings/{id}`

Ejemplo:

```text
GET /api/v1/product-mappings/1
```

Respuesta esperada: `200 OK`.

### Consultar mapeos con paginación

`GET /api/v1/product-mappings?storeId=STORE-1&provider=UberEats&page=1&pageSize=20`

Respuesta esperada: `200 OK`.

### Resolver productos de una orden

`POST /api/v1/product-mappings/resolve`

Ejemplo:

```json
{
  "storeId": "STORE-1",
  "provider": "UberEats",
  "externalItemIds": [
    "UE-OLD-9",
    "UE-NOT-MAPPED-001"
  ]
}
```

Respuesta esperada: `200 OK`, con las colecciones `resolved` y `missing`.

`PUT /api/v1/product-mappings/{id}`

Permite actualizar los datos de un mapeo existente.

Respuesta esperada: 200 OK.

Eliminar un mapeo

`DELETE /api/v1/product-mappings/{id}`

Permite eliminar un mapeo existente.

Respuesta esperada: 204 No Content.

## 8. Manejo de errores

La API utiliza un formato uniforme:

```json
{
  "errorCode": "ERROR_CODE",
  "message": "Descripción del error."
}
```

Códigos HTTP implementados:

| HTTP | Código | Descripción |
|---|---|---|
| 400 | VALIDATION_ERROR | Datos de entrada inválidos |
| 404 | MAPPING_NOT_FOUND | Mapeo inexistente |
| 409 | DUPLICATE_MAPPING | Mapeo duplicado |
| 422 | POS_PRODUCT_NOT_FOUND | Producto POS inexistente |
| 422 | POS_PRODUCT_INACTIVE | Producto POS inactivo |
| 500 | INTERNAL_SERVER_ERROR | Error inesperado |

## 9. Pruebas

Ejecutar todas las pruebas:

```powershell
dotnet test
```

El proyecto cuenta con pruebas unitarias y de integración.
- Pruebas unitarias: validan la lógica de negocio utilizando xUnit y Moq.
- Pruebas de integración: utilizan WebApplicationFactory para validar los endpoints HTTP.
- Pruebas de concurrencia: verifican que dos solicitudes simultáneas para crear el mismo mapeo produzcan una respuesta 201 Created y otra 409 Conflict, evitando duplicados y errores 500.

### 10. Ejemplos HTTP

El archivo `ProductMappingApi.http`, ubicado en la raíz de la solución,
contiene ejemplos para probar las operaciones:

- Crear un mapeo.
- Consultar un mapeo por ID.
- Consultar mapeos con paginación.
- Resolver productos de una orden.
- Actualizar un mapeo.
- Eliminar un mapeo.

Se puede utilizar la extensión REST Client de Visual Studio Code.

## 11. Decisiones técnicas y supuestos

- Se utilizó SQLite para mantener una persistencia sencilla y fácil de ejecutar localmente.
- Se implementó un índice único en base de datos para reforzar la regla de unicidad de los mapeos.
- La lógica de negocio se mantiene en Application, evitando colocar reglas de dominio directamente en los controladores.
- Se utilizaron interfaces de repositorio para desacoplar la lógica de negocio de la persistencia.
- Se implementó middleware para centralizar el manejo de excepciones.
- Se utilizaron migraciones de Entity Framework Core para administrar el esquema de la base de datos.
- Para las pruebas unitarias se utilizo Moq porque resuelve adecuadamente nuestra necesidad, se integra con nuestra arquitectura y nos permite escribir pruebas unitarias claras y mantenibles.

## 12. Mejoras futuras

Con más tiempo se podrían implementar:

- Capa de Seguridad Extra (Token) Autenticación y autorización.
- Validacion de usuario y contraseña para Swagger
- Registro estructurado y monitoreo de errores.
- Paginación y filtros adicionales.
- Pruebas de concurrencia con una base de datos orientada a producción.
- Docker y configuración para despliegues.
- Pipeline CI/CD.
- Pruebas de rendimiento.
- Configuración de secretos mediante variables de entorno o un gestor de secretos.

## 13. Herramientas de apoyo

Se utilizó ChatGPT como herramienta de apoyo durante el desarrollo, revisión de errores, análisis de arquitectura y elaboración de pruebas y documentación. Las decisiones y validaciones finales se realizaron sobre el código y los resultados de ejecución del proyecto.