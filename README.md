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
