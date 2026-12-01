# RESPUESTAS

# Parte 2 — Mantenimiento

## 1. Revisión de código

El endpoint presenta varios problemas que podrían provocar vulnerabilidades, inconsistencias en los datos y respuestas HTTP incorrectas en producción.

### Problemas encontrados (del más grave al menos grave)

**1. Vulnerabilidad de SQL Injection**

El código construye una consulta SQL concatenando directamente `request.PosProductId`:

```C#
.FromSqlRaw("SELECT * FROM PosProducts WHERE Id = '" + request.PosProductId + "'")
```

- **Riesgo:** un usuario podría manipular el valor recibido para alterar la consulta SQL y acceder o modificar información de la base de datos.
- **Corrección:** utilizar consultas LINQ de Entity Framework Core o consultas SQL parametrizadas. En nuestra solución utilizamos LINQ a través de los repositorios, evitando concatenar valores recibidos del cliente.

**2. Manejo incorrecto de excepciones**

El bloque `catch (Exception)` devuelve `Results.Ok()` sin informar que ocurrió un error.

- **Riesgo:** errores de base de datos o fallos inesperados se reportarían como operaciones exitosas, dificultando el diagnóstico y provocando que los consumidores crean que el mapeo fue creado.
- **Corrección:** implementar un manejo centralizado de excepciones, registrar los errores y devolver el código HTTP correspondiente. En nuestra solución utilizamos `ExceptionHandlingMiddleware`.

**3. Validación incompleta de duplicados**

La consulta:

```C#
db.ProductMappings.Any(m =>
    m.ExternalItemId == request.ExternalItemId)
```

Solamente compara `ExternalItemId`, sin considerar `StoreId` ni `Provider`.

- **Riesgo:** se impediría crear un mismo producto externo para tiendas o proveedores diferentes, aunque sean combinaciones válidas.
- **Corrección:** validar la combinación `StoreId + Provider + ExternalItemId` e implementar un índice único en la base de datos para garantizar la regla incluso ante solicitudes simultáneas.

En nuestra solución esta regla está implementada mediante un índice único en `AppDbContext` y el repositorio `ProductMappingRepository`.

**4. Condición de carrera al crear mapeos**

La validación de duplicados se realiza antes de insertar el registro.

- **Riesgo:** dos solicitudes simultáneas podrían consultar que el registro no existe e intentar insertarlo. Esto puede generar duplicados o excepciones no controladas.
- **Corrección:** no depender exclusivamente de una validación previa. La base de datos debe garantizar la unicidad y la aplicación debe traducir los conflictos de clave única a HTTP 409.
- **Implementación:** nuestra solución utiliza SQLite con un índice único y convierte la violación de unicidad en `ConflictException`. Además, contamos con una prueba de integración que verifica dos solicitudes simultáneas: una obtiene 201 y la otra 409, sin producir 500.

**5. Códigos HTTP incorrectos**

Cuando el producto POS no existe, el endpoint devuelve `200 OK` con un objeto de error. También devuelve `200 OK` cuando crea correctamente un mapeo.

- **Riesgo:** los consumidores no pueden distinguir correctamente entre una operación exitosa y una fallida.
- **Corrección:** utilizar códigos HTTP semánticamente adecuados: `201 Created` al crear un recurso, `404 Not Found` cuando corresponda a un recurso inexistente y `422 Unprocessable Entity` cuando el producto POS no existe o está inactivo, según las reglas de negocio de esta API.

**6. Uso de operaciones síncronas de Entity Framework Core**

Se utilizan `FirstOrDefault()`, `Any()` y `SaveChanges()` en lugar de sus equivalentes asíncronos.

- **Riesgo:** se bloquean hilos durante las operaciones de base de datos, reduciendo la capacidad de atender solicitudes concurrentes.
- **Corrección:** utilizar `FirstOrDefaultAsync()`, `AnyAsync()` y `SaveChangesAsync()`, junto con `async/await` y `CancellationToken`.

**7. Uso de DateTime.Now**

La fecha se asigna utilizando la hora local del servidor.

- **Riesgo:** los registros podrían tener fechas inconsistentes si la aplicación se ejecuta en servidores con diferentes zonas horarias.
- **Corrección:** utilizar `DateTime.UtcNow` y almacenar las fechas en UTC.

**8. Falta de validación de los datos de entrada**

El endpoint no muestra validaciones para campos obligatorios, longitud de cadenas ni valores permitidos para `Provider`.

- **Riesgo:** podrían almacenarse datos incompletos o proveedores no soportados.
- **Corrección:** validar los DTO de entrada, los campos obligatorios y los valores permitidos antes de ejecutar la lógica de negocio.

### 2. ¿Cómo quedaría corregido?

La implementación de la Parte 1 ya resuelve estos problemas mediante una arquitectura organizada y responsabilidades separadas.

Los archivos donde se pueden verificar las correcciones son:

| Archivo | Responsabilidad |
|---|---|
| `ProductMappingsController.cs` | Expone el endpoint y utiliza respuestas HTTP apropiadas. |
| `CreateProductMappingRequest.cs` | Define los datos de entrada del endpoint. |
| `ProductMappingService.cs` | Contiene las validaciones y reglas de negocio. |
| `ProductMappingRepository.cs` | Implementa las consultas y operaciones asíncronas con EF Core. |
| `AppDbContext.cs` | Define las relaciones y el índice único de la combinación StoreId, Provider y ExternalItemId. |
| `ExceptionHandlingMiddleware.cs` | Centraliza el manejo de excepciones y las respuestas HTTP. |
| `ProductMappingsControllerTests.cs` | Contiene pruebas de integración de los endpoints, incluyendo la concurrencia. |

La solución evita colocar directamente las consultas y reglas de negocio dentro del endpoint, utiliza operaciones asíncronas, almacena fechas UTC y garantiza la unicidad desde la base de datos.

---

## 2. Reporte de bug

**Reporte de soporte:**

«Desde el lunes, algunas órdenes de Uber Eats de la tienda STORE-7 llegan al POS sin algunos productos. El log de resolve marca esos códigos como NOT_MAPPED, pero en el portal los mapeos aparecen creados».

### 1. ¿Qué revisaría primero y en qué orden?

Primero intentaría reproducir el problema utilizando una orden afectada y los códigos externos que aparecen como `NOT_MAPPED`.

Seguiría este orden:

1. Identificar los códigos externos afectados, la tienda `STORE-7`, el proveedor `UberEats` y la fecha de las órdenes.
2. Consultar directamente la base de datos para verificar que los mapeos existen y que sus valores coinciden exactamente con los códigos recibidos.
3. Revisar el endpoint y el servicio `resolve`, verificando que utilicen los mismos criterios de búsqueda: tienda, proveedor y producto externo.
4. Revisar los logs de la aplicación para identificar errores, cambios recientes, despliegues o diferencias entre los ambientes.
5. Verificar que el portal y la API consulten la misma base de datos y que no exista información desactualizada por caché o réplicas.

### 2. Tres causas posibles y cómo confirmarlas o descartarlas

**Causa 1. Diferencias en los identificadores externos**

El código recibido en la orden podría contener espacios, diferencias de mayúsculas y minúsculas o caracteres adicionales respecto al identificador almacenado.

- **Cómo confirmarlo:** comparar el valor recibido en el webhook con el valor almacenado en la base de datos, incluyendo su longitud y representación exacta.
- **Cómo descartarlo:** verificar que ambos valores sean idénticos después de aplicar las reglas de normalización definidas.

**Causa 2. Diferencias en los criterios de búsqueda**

El portal podría mostrar un mapeo existente, pero el proceso de resolución podría estar consultando con otro `StoreId` o un proveedor diferente.

- **Cómo confirmarlo:** revisar los parámetros que recibe el proceso `resolve` y ejecutar la consulta utilizando exactamente la misma combinación de tienda, proveedor y producto externo.
- **Cómo descartarlo:** comprobar que los parámetros utilizados por el portal y por el servicio de resolución coincidan.

**Causa 3. Diferencias de base de datos o información desactualizada**

El portal y el proceso `resolve` podrían estar conectados a diferentes bases de datos, ambientes o réplicas con retraso de sincronización.

- **Cómo confirmarlo:** revisar las cadenas de conexión y la configuración de ambos componentes, así como la fecha de actualización de los registros.
- **Cómo descartarlo:** ejecutar consultas directamente sobre la misma base de datos utilizada por el servicio de resolución y comparar los resultados con el portal.

### 3. ¿Cómo lo corregiría y cómo evitaría que vuelva a pasar?

Primero corregiría la causa identificada, asegurándome de que el portal y el servicio `resolve` utilicen la misma fuente de datos y los mismos criterios de búsqueda.

Si el problema está relacionado con identificadores inconsistentes, implementaría una política de normalización al recibir y almacenar los códigos externos, siempre respetando las reglas de identificación definidas por cada proveedor.

También agregaría logs estructurados que permitan identificar `StoreId`, `Provider`, `ExternalItemId` y el resultado de cada resolución, evitando registrar información sensible.

Para prevenir futuras incidencias, incorporaría pruebas de integración que creen un mapeo y posteriormente verifiquen que el proceso `resolve` pueda encontrarlo utilizando exactamente los mismos parámetros.

Finalmente, agregaría monitoreo de productos no resueltos y alertas cuando aumente significativamente la cantidad de resultados `NOT_MAPPED`.

---

# Parte 3 — Preguntas cortas

## 1. En tu solución, ¿qué proyecto referencia a cuál y por qué? ¿Qué problema tendrías si Domain referenciara EF Core?

La capa Domain es independiente y contiene las entidades y enumeraciones del negocio.  
Application referencia a Domain porque utiliza sus entidades y reglas para implementar los casos de uso.  
Infrastructure implementa las interfaces de Application y utiliza Domain para persistir sus entidades; Api conecta las capas para exponer los endpoints.  
Si Domain referenciara EF Core, quedaría acoplado a una tecnología de persistencia, dificultando su reutilización, mantenimiento y pruebas independientes.

## 2. ¿Dónde validas que el producto POS exista y esté activo, y por qué ahí? ¿En qué se diferencia de validar que externalItemId no venga vacío?

Valido que el producto POS exista y esté activo dentro de `ProductMappingService`, utilizando el repositorio de productos POS.  
Esta validación pertenece a Application porque es una regla de negocio que debe cumplirse antes de crear o resolver un mapeo.  
En cambio, validar que `externalItemId` no venga vacío es una validación de entrada, que permite rechazar datos incompletos antes de ejecutar el caso de uso.  

## 3. Da un ejemplo de tu API para 400, 404, 409 y 422. ¿Por qué un duplicado es 409 y no 400?

En mi API, `400` se devuelve cuando los datos de entrada son inválidos; `404`, cuando se consulta o modifica un mapeo inexistente; `409`, cuando se intenta crear una combinación de tienda, proveedor y producto externo que ya existe.  
El código `422` se utiliza cuando el producto POS no existe o está inactivo.  
Un duplicado es `409` porque la solicitud puede ser válida por su estructura, pero entra en conflicto con el estado actual de los datos.  
En cambio, `400` indica que la solicitud tiene datos incorrectos o no cumple las validaciones de entrada.

## 4. Hay que agregar el campo obligatorio externalItemName a los mapeos que ya existen en producción. ¿Cómo harías el cambio sin detener la API ni romper a quien ya la usa?

Primero agregaría `ExternalItemName` como una columna nullable mediante una migración compatible con los registros existentes.  
Después desplegaría una versión de la API que pueda leer el campo aunque sea nulo y que lo solicite en las nuevas operaciones.  

## 5. Una plataforma reenvía el mismo webhook de una orden tres veces porque tardamos en responder. ¿Cómo evitas crear tres órdenes?

Implementaría idempotencia utilizando el identificador único del evento o de la orden proporcionado por la plataforma.  
Al recibir un webhook, verificaría si ese identificador ya fue procesado y registrado.  
También crearía un índice único en la base de datos para impedir que dos solicitudes simultáneas procesen el mismo evento como nuevo.  
El registro de idempotencia y la creación de la orden deberían realizarse dentro de una transacción para evitar inconsistencias.  
Si el evento ya fue procesado, devolvería una respuesta exitosa sin volver a crear la orden.

## 6. ¿Cómo manejas la cadena de conexión y las llaves de las plataformas entre desarrollo, pruebas y producción? ¿Qué nunca debe llegar al repositorio?

En desarrollo utilizaría archivos de configuración locales y User Secrets para almacenar valores sensibles.  
En pruebas utilizaría configuraciones aisladas y bases de datos independientes para evitar afectar información real.  
En producción utilizaría variables de entorno o un gestor de secretos, con permisos limitados y rotación de credenciales.  
