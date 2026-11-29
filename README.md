# Online Bookstore

**Autora:** Noelia Kassandra Mendoza Jiler

**Taller:** Aplicación de consistencia transaccional — SOLID, patrones de diseño y ACID

La aplicación administra libros y registra compras en PostgreSQL. Usa ASP.NET Core MVC con .NET 10, Razor, Bootstrap y Npgsql. Docker Compose ejecuta PostgreSQL 16. La aplicación web se ejecuta con el SDK de .NET.

## Requisitos

- SDK de .NET 10 y Docker con el complemento Docker Compose.
- PowerShell para los comandos y la prueba concurrente.
- DataGrip o `psql` para consultar la base durante la demostración.

## Base de datos

El [repositorio de referencia](https://github.com/alomariaDev/online-bookstoreBD) proporciona el esquema normalizado. Las tablas utilizadas son `clientes`, `libros`, `pedidos` y `detalle_pedido`. En `database/` se conservan el esquema de origen `schema_libreria.sql`, los tres CSV y `migracion_datos.sql`, que importa los datos. El ajuste `03-baja-logica.sql` añade el campo `libros.activo` para conservar el historial de compras. Los tres scripts se ejecutan en ese orden al inicializar un volumen vacío.

## Instalación y ejecución

Ejecuta los comandos desde la carpeta que contiene `OnlineBookstore.csproj`.

```powershell
dotnet --version
docker compose version
Copy-Item database/.env.example database/.env
```

Abre `database/.env` y asigna una contraseña local a `POSTGRES_PASSWORD`. Si ya existe un volumen inicializado, usa la contraseña con la que se creó.

| Configuración | Valor o uso |
| --- | --- |
| `POSTGRES_DB` | `online_bookstorebd` por defecto. |
| `POSTGRES_USER` | `bookstore_user` por defecto. |
| `POSTGRES_PASSWORD` | Contraseña local requerida por Docker Compose. |
| `POSTGRES_PORT` | Puerto publicado en Windows. Por defecto, `5432`. |
| `ConnectionStrings:Bookstore` | Cadena de conexión de MVC. Se puede asignar por secretos de usuario o por la variable `ConnectionStrings__Bookstore`. |
| `Notificaciones__Canal` | `Adapter` por defecto. Usa `Consola` para demostrar la sustitución del notificador. |

```powershell
docker compose -p database --env-file database/.env -f database/docker-compose.yml up -d --wait postgres
dotnet restore
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Bookstore" "Host=localhost;Port=5432;Database=online_bookstorebd;Username=bookstore_user;Password=TU_CLAVE"
dotnet run --launch-profile http
```

Sustituye `TU_CLAVE` por la contraseña de PostgreSQL y ajusta la cadena si cambiaste otros valores. Abre [Online Bookstore](http://localhost:5064/). El perfil `http` activa el modo de desarrollo y los controles de demostración. La aplicación usa los clientes **#1** y **#2** del conjunto inicial para las pruebas y se abre directamente en el catálogo. El puerto `5064` debe estar disponible para iniciar otra instancia de la aplicación.

## Restaurar el respaldo entregado

El archivo `database/BD_MendozaJilerNoeliaKassandra.backup` tiene formato personalizado de `pg_dump`. Para conservar la base inicial, restáuralo en una base vacía con otro nombre.

### Dentro de Docker

Con PostgreSQL iniciado y los valores predeterminados de usuario y contenedor:

```powershell
docker cp database/BD_MendozaJilerNoeliaKassandra.backup online-bookstore-postgres:/tmp/online_bookstore.backup
docker exec online-bookstore-postgres createdb -U bookstore_user online_bookstore_restaurada
docker exec online-bookstore-postgres pg_restore -U bookstore_user -d online_bookstore_restaurada --no-owner --no-privileges --exit-on-error /tmp/online_bookstore.backup
docker exec online-bookstore-postgres psql -U bookstore_user -d online_bookstore_restaurada -c "SELECT COUNT(*) FROM public.libros;"
```

### Fuera de Docker

Con PostgreSQL 16 o posterior y las herramientas cliente disponibles:

```powershell
createdb -h localhost -p 5432 -U bookstore_user online_bookstore_restaurada
pg_restore -h localhost -p 5432 -U bookstore_user -d online_bookstore_restaurada --no-owner --no-privileges --exit-on-error database/BD_MendozaJilerNoeliaKassandra.backup
```

Si ese nombre ya existe, elige otro nombre libre para ambos comandos. Para usar la restauración desde MVC, cambia `Database=online_bookstorebd` por `Database=online_bookstore_restaurada` en el secreto de usuario y reinicia la aplicación.

## Pruebas del taller

### CRUD y transacción

1. En **Libros**, registra un libro con stock inicial 5. Búscalo por su ID y edita su título, autor o precio.
2. En **Comprar**, elige el cliente #1 y compra dos unidades. La aplicación informa el `COMMIT` y muestra **Ver pedido**. El catálogo debe reflejar stock 3.
3. Intenta comprar otras dos unidades y activa **Simular fallo antes del COMMIT**. El error se provoca después de insertar el pedido y el detalle y descontar el stock. El `ROLLBACK` deja el stock en 3. Busca el ID fallido en **Pedidos** para comprobar que no aparece.
4. Para comprobar las reglas de consistencia, intenta comprar con cantidad cero o por encima del stock. La compra debe rechazarse. El esquema protege también las claves foráneas, el stock no negativo y la cantidad positiva.
5. Para demostrar la baja lógica, desactiva el libro después de las compras. Debe salir del catálogo. Se puede seguir viendo el pedido confirmado en **Pedidos**.

### Concurrencia

Registra un libro activo con stock 1 y copia su ID. Sustituye el valor que solicita el primer comando por ese número.

```powershell
$libroId = Read-Host "ID del libro con stock 1"
.\scripts\Probar-Concurrencia.ps1 -LibroId $libroId -UrlBase "http://localhost:5064"
```

El script envía dos solicitudes en sesiones independientes con los clientes #1 y #2. Debe resultar un `COMMIT` y un rechazo por stock. Comprueba el stock final 0 y un solo pedido con una unidad. Usa un libro nuevo con stock 1 para cada repetición.

### Durabilidad

Selecciona el ID de un pedido confirmado y abre su detalle. Detén la aplicación con **Ctrl+C**, reinicia PostgreSQL con los comandos siguientes y vuelve a iniciar MVC. Consulta el mismo ID en **Pedidos**.

```powershell
docker restart online-bookstore-postgres
docker exec online-bookstore-postgres pg_isready -U bookstore_user -d online_bookstorebd
dotnet run --launch-profile http
```

Ejecuta `dotnet run` una vez que `pg_isready` indique que el servidor acepta conexiones.

### Proxy, Observer y Adapter

En la terminal de la aplicación, una compra exitosa registra primero la intercepción de `CompraProxy` y luego el `COMMIT`. Después aparecen auditoría y notificación para el mismo ID. El adaptador convierte el evento en destinatario, asunto y mensaje, y el proveedor simulado registra lo que recibió. Un intento revertido no genera el evento `CompraConfirmada`.

### Circuit Breaker

Con el perfil de desarrollo, abre [Circuit Breaker](http://localhost:5064/DemoCircuito).

1. Pulsa **Hacer fallar proveedor** y **Enviar prueba** tres veces. El circuito pasa de `CLOSED` a `OPEN`.
2. Envía otra prueba antes de 10 segundos. Debe aparecer el mensaje de bloqueo sin contactar al proveedor.
3. Tras 10 segundos, envía una prueba con el proveedor aún fallando para observar `OPEN → HALF-OPEN → OPEN` en la terminal.
4. Pulsa **Recuperar proveedor**, espera 10 segundos desde la última apertura y envía una prueba. La llamada exitosa produce `OPEN → HALF-OPEN → CLOSED`. Las transiciones aparecen en la terminal y el estado actual se ve en el panel.

### SOLID

| Principio | Aplicación |
| --- | --- |
| S | `CompraPostgres` gestiona la transacción. Auditoría y notificación tienen responsabilidades propias. |
| O | `CompraService` recibe una colección de observadores. Se pueden registrar otros observadores en `Program.cs`. |
| L | `NotificacionAdapter` y `NotificadorConsola` implementan `INotificadorCompra`. El observador funciona con ambos. |
| I | Los contratos de catálogo, edición y notificación exponen las operaciones que necesita cada consumidor. |
| D | `CompraService` depende de `ICompraTransaccional` e `IObservadorCompra`. La implementación se asigna en `Program.cs`. |

Para demostrar Liskov, detén la aplicación, ejecuta `$env:Notificaciones__Canal = 'Consola'` en PowerShell y vuelve a iniciar MVC. Confirma una compra y revisa los mensajes de consola. Para volver al canal predeterminado, detén la aplicación y ejecuta `Remove-Item Env:Notificaciones__Canal` antes de iniciarla de nuevo.

## Laboratorio de gestión de errores

La API de compras reutiliza la misma transacción del taller. La respuesta de error incluye `status`, `code`, `message` y `requestId`. Busca el `requestId` en la consola para consultar el diagnóstico.

### Restricción única y concurrencia por API

Desde la carpeta del proyecto, con la aplicación y PostgreSQL en ejecución:

```powershell
.\scripts\Probar-PersistenciaApi.ps1 -UrlBase "http://localhost:5064"
```

El script registra un libro de prueba con stock 1 e ISBN nuevo mediante `POST /api/libros`. Repite la inserción con el mismo ISBN y espera `409 PERSISTENCE_CONFLICT`. PostgreSQL registra la violación de unicidad con SQLSTATE `23505` y el manejador devuelve un mensaje seguro. Luego envía dos compras de una unidad para los clientes #1 y #2. Espera una respuesta `201`, una `409 INSUFFICIENT_STOCK` y stock final 0. Puedes elegir otros clientes existentes con `-ClienteA` y `-ClienteB`.

Para comprobar el resultado directamente en PostgreSQL, reemplaza `123` por el ID de libro que imprime el script:

```sql
SELECT l.libro_id, l.stock,
       (SELECT COUNT(*) FROM public.libros WHERE isbn = l.isbn) AS libros_con_isbn,
       COUNT(DISTINCT d.pedido_id) AS pedidos,
       COUNT(d.detalle_id) AS detalles,
       COALESCE(SUM(d.cantidad), 0) AS unidades
FROM public.libros l
LEFT JOIN public.detalle_pedido d USING (libro_id)
WHERE l.libro_id = 123
GROUP BY l.libro_id, l.stock, l.isbn;
```

El resultado esperado es stock 0, un libro con ese ISBN, un pedido y un detalle de una unidad. Ejecuta el script sobre una base de demostración, porque crea un libro y confirma una compra en cada ejecución.

### Autenticación y autorización

La ruta `GET /api/administracion/pedidos` está disponible en modo Development y exige el rol Administrador. Para configurar dos identidades de prueba, ejecuta en la terminal donde vas a iniciar la aplicación:

```powershell
$env:AccesoLaboratorio__TokenLector = (New-Guid).ToString('N') + (New-Guid).ToString('N')
$env:AccesoLaboratorio__TokenAdministrador = (New-Guid).ToString('N') + (New-Guid).ToString('N')
Start-Process powershell -ArgumentList '-NoExit', '-Command', 'dotnet run --launch-profile http'
```

Las variables contienen tokens distintos de 64 caracteres hexadecimales. La ventana nueva hereda esos valores y muestra los registros de la aplicación. Ejecuta las solicitudes desde la terminal original. El encabezado `Authorization` usa el esquema `Bearer`. Los tokens de prueba se generan en tu equipo y no se guardan en el repositorio.

Con la aplicación activa y los tokens disponibles en la terminal de pruebas, ejecuta:

```powershell
$url = 'http://localhost:5064/api/administracion/pedidos'
curl.exe -i $url
curl.exe -i -H "Authorization: Bearer $env:AccesoLaboratorio__TokenLector" $url
curl.exe -i -H "Authorization: Bearer $env:AccesoLaboratorio__TokenAdministrador" $url
```

La primera solicitud devuelve `401 AUTHENTICATION_REQUIRED` y el encabezado `WWW-Authenticate: Bearer`. La segunda devuelve `403 ACCESS_DENIED` porque el rol Lector carece del permiso. La tercera devuelve `200` con los resúmenes de pedidos. Las respuestas 401 y 403 incluyen el `requestId` para buscarlas en los registros.

### Dependencia HTTP y Circuit Breaker

Para este laboratorio, el simulador puede ejecutarse en un proceso HTTP separado. Abre dos terminales en la carpeta del proyecto. En la primera, inicia el simulador:

```powershell
dotnet run --no-launch-profile -- --simulador-proveedor
```

En la segunda, con PostgreSQL iniciado, configura la URL e inicia Online Bookstore:

```powershell
$env:Proveedor__Url = 'http://127.0.0.1:5071'
dotnet run --launch-profile http
```

Desde una tercera terminal, ejecuta esta secuencia sin pausas entre las llamadas:

```powershell
$proveedor = 'http://127.0.0.1:5071'
$prueba = 'http://localhost:5064/api/notificaciones/prueba'

curl.exe -i -X PUT "$proveedor/modo/invalido"
curl.exe -i -X POST $prueba
curl.exe -i -X PUT "$proveedor/modo/lento"
curl.exe -i -X POST $prueba
curl.exe -i -X PUT "$proveedor/modo/caido"
curl.exe -i -X POST $prueba
curl.exe "$proveedor/estado"
curl.exe -i -X POST $prueba
curl.exe "$proveedor/estado"
```

| Solicitud de prueba | Respuesta esperada |
| --- | --- |
| Modo `invalido` | `502 INVALID_PROVIDER_RESPONSE`. El proveedor envía JSON mal formado. |
| Modo `lento` | `504 PROVIDER_TIMEOUT`. La aplicación espera hasta 2 segundos y el proveedor tarda 5. |
| Modo `caido` | `503 PROVIDER_UNAVAILABLE`. El proveedor responde con 503. Una conexión que falla de inmediato también se clasifica como indisponibilidad. |
| Llamada con el circuito abierto | `503 CIRCUIT_OPEN`. El contador `recibidas` del simulador conserva el mismo valor. |

Tras los tres fallos, devuelve el simulador al modo normal y espera a que termine la pausa del circuito:

```powershell
curl.exe -i -X PUT "$proveedor/modo/normal"
Start-Sleep -Seconds 10
curl.exe -i -X POST $prueba
```

Debe devolver `200`. La consola registra `OPEN → HALF-OPEN → CLOSED`. Los errores devuelven el `requestId` para localizar el diagnóstico. La ruta de prueba llama al mismo Adapter y Circuit Breaker de la compra y se habilita en Development cuando se configura `Proveedor__Url`. Una compra confirmada conserva su pedido aunque falle la notificación posterior.

Para volver al simulador interno del taller, detén Online Bookstore, elimina la variable con `Remove-Item Env:Proveedor__Url` en esa terminal y vuelve a iniciar la aplicación.

### Error inesperado y protección de la respuesta

Con el perfil `http` activo, ejecuta:

```powershell
curl.exe -i -H "Accept: text/html" http://localhost:5064/api/laboratorio/error-inesperado
```

La API devuelve `500 INTERNAL_ERROR`, un mensaje genérico y un `requestId`, incluso si el cliente solicita HTML. Busca el mismo identificador en la consola. El registro muestra `InvalidOperationException`, el mensaje técnico y la traza. La ruta de prueba existe únicamente en Development.

### Fallo transaccional e indisponibilidad de PostgreSQL

Para provocar un fallo dentro de una compra, elige un libro activo con al menos una unidad y envía `simularFallo: true` al endpoint de compras en Development:

```powershell
$libroId = [long](Read-Host "ID del libro activo con stock")
$cuerpo = @{ clienteId = 1; libroId = $libroId; cantidad = 1; simularFallo = $true } | ConvertTo-Json -Compress
$archivo = New-TemporaryFile
try {
    Set-Content -LiteralPath $archivo.FullName -Value $cuerpo -Encoding ASCII
    curl.exe -i -H "Content-Type: application/json" --data-binary "@$($archivo.FullName)" http://localhost:5064/api/compras
} finally {
    Remove-Item -LiteralPath $archivo.FullName
}
```

El resultado esperado es `500 TRANSACTION_ROLLED_BACK`. Compara el stock antes y después y busca el pedido del intento en los registros, usando el `requestId` de la respuesta. Ese ID de pedido debe tener cero filas en `pedidos` y `detalle_pedido`.

Para probar indisponibilidad, ejecuta la siguiente secuencia únicamente con el contenedor de PostgreSQL del laboratorio. Mantén MVC en ejecución y usa el ID de un pedido que exista en tu base.

```powershell
$pedidoId = [long](Read-Host "ID de un pedido confirmado")
$pedido = "http://localhost:5064/api/compras/$pedidoId"
curl.exe -i $pedido
docker stop online-bookstore-postgres
if ($LASTEXITCODE -ne 0) { throw 'No se pudo detener el contenedor de prueba.' }
try {
    curl.exe -i $pedido
} finally {
    docker start online-bookstore-postgres
}
```

La consulta pasa de `200` a `503 DATABASE_UNAVAILABLE` mientras el contenedor está detenido. Tras iniciar el contenedor, espera a que PostgreSQL acepte conexiones y vuelve a consultar el mismo pedido.

### Matriz de resultados verificados

Las solicitudes se probaron contra instancias locales. Las pruebas con escrituras o interrupciones se ejecutaron sobre una copia temporal de PostgreSQL.

| Caso | Solicitud o condición | Esperado | Observado y evidencia |
| --- | --- | --- | --- |
| HTTP-01 | Compra con cantidad cero | 400 | 400 `VALIDATION_ERROR`. JSON con identificador de solicitud. |
| HTTP-02 | Compra con JSON mal formado | 400 | 400 `VALIDATION_ERROR`. Mensaje genérico de validación. |
| HTTP-03 | Consulta administrativa sin token | 401 | 401 `AUTHENTICATION_REQUIRED`. Encabezado `WWW-Authenticate: Bearer`. |
| HTTP-04 | Consulta administrativa con token inválido | 401 | 401 `AUTHENTICATION_REQUIRED`. Se registra el identificador sin exponer la credencial. |
| HTTP-05 | Consulta administrativa con token de lector | 403 | 403 `ACCESS_DENIED`. La credencial es válida y el rol carece del permiso. |
| HTTP-06 | Consulta de un pedido inexistente | 404 | 404 `RESOURCE_NOT_FOUND`. |
| HTTP-07 | Compra de un libro inexistente | 404 | 404 `BOOK_NOT_FOUND`. |
| HTTP-08 | `PUT /api/compras` | 405 | 405 `METHOD_NOT_ALLOWED`. |
| HTTP-09 | Compra que excede el stock | 409 | 409 `INSUFFICIENT_STOCK`. La compra se revierte. |
| HTTP-10 | Segundo registro con el mismo ISBN | 409 | 409 `PERSISTENCE_CONFLICT`. El log correlacionado contiene SQLSTATE `23505` y `libros_isbn_key`. |
| HTTP-11 | Enviar `text/plain` a `POST /api/compras` | 415 | 415 `UNSUPPORTED_MEDIA_TYPE`. |
| HTTP-12 | Excepción inesperada | 500 | 500 `INTERNAL_ERROR`. Mensaje genérico en la API y traza técnica en consola con el mismo `requestId`. |
| HTTP-13 | Fallo simulado antes del `COMMIT` | 500 | 500 `TRANSACTION_ROLLED_BACK`. Se verificó la reversión. |
| HTTP-14 | JSON inválido devuelto por el proveedor | 502 | 502 `INVALID_PROVIDER_RESPONSE`. |
| HTTP-15 | Consulta con PostgreSQL detenido | 503 | 503 `DATABASE_UNAVAILABLE`. |
| HTTP-16 | El proveedor devuelve 503 | 503 | 503 `PROVIDER_UNAVAILABLE`. |
| HTTP-17 | Solicitud durante `OPEN` | 503 | 503 `CIRCUIT_OPEN`. El contador del proveedor siguió en 4. |
| HTTP-18 | Proveedor que tarda más de 2 segundos | 504 | 504 `PROVIDER_TIMEOUT`. |
| HTTP-19 | Conexión de PostgreSQL interrumpida durante una compra | 503 | 503 `DATABASE_UNAVAILABLE`. La causa original se conserva aunque el cliente de base de datos ya no pueda confirmar el `ROLLBACK`. Stock y conteos iguales antes y después. |
| Control-01 | Compra válida y consulta posterior | 201 y 200 | Se confirmó el pedido y se pudo consultar por su ID. |
| Control-02 | Consulta administrativa con token de administrador | 200 | Se obtuvieron 12 resúmenes de pedidos. |
| Control-03 | Proveedor recuperado después de la espera | 200 | La consola registró `OPEN → HALF-OPEN → CLOSED`. |
| Control-04 | Compra válida con el circuito abierto | 201 y 200 | El pedido se guardó y se pudo consultar. El contador del proveedor no aumentó. |
| P1 | Violación de la restricción única de ISBN | 409 y un solo libro con ese ISBN | Se conservó el libro original y la segunda inserción se rechazó con `PERSISTENCE_CONFLICT`. |
| P2 | Fallo antes del `COMMIT`, tras las tres escrituras | `ROLLBACK` y estado inicial intacto | Stock 2, 516 pedidos y 516 detalles tanto antes como después en la copia de prueba. |
| P3 | Dos solicitudes sobre la última unidad | Un 201 y un 409; stock 0 | Se confirmó un solo pedido con un detalle de una unidad. La segunda solicitud devolvió `INSUFFICIENT_STOCK`. |
| P4 | Indisponibilidad temporal de PostgreSQL | 503 con respuesta segura | Se interrumpió el contenedor de prueba y se observó `DATABASE_UNAVAILABLE`. El `requestId` permitió ubicar el fallo en la consola. |

### Panel web de administración

Registra una cuenta desde `/Identity/Account/Register`. Para darle el rol Administrador, ejecuta el siguiente comando desde la carpeta del proyecto, con la cadena de conexión de la misma base donde registraste la cuenta:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$correo = Read-Host "Correo de la cuenta registrada"
dotnet run --no-launch-profile -- --asignar-administrador $correo
```

El comando termina después de asignar el rol. Si ya habías iniciado sesión, cierra la sesión y vuelve a entrar. El enlace **Administración** aparece en el menú y abre `/Administracion`. Desde ahí puedes consultar los pedidos recientes y acceder a las pantallas del catálogo. Si visitas la URL sin sesión, la aplicación te lleva a iniciar sesión. Una cuenta sin el rol Administrador recibe la página de acceso denegado.
