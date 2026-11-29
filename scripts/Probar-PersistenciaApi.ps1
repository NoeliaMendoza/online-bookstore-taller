param(
    [string]$UrlBase = 'http://localhost:5064',
    [long]$ClienteA = 1,
    [long]$ClienteB = 2
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$http = [System.Net.Http.HttpClient]::new()
$http.Timeout = [TimeSpan]::FromSeconds(25)
$base = $UrlBase.TrimEnd('/')

function Convertir-Respuesta($respuesta) {
    try {
        $cuerpo = $respuesta.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        [pscustomobject]@{
            Status = [int]$respuesta.StatusCode
            Json = ConvertFrom-Json -InputObject $cuerpo
        }
    } finally {
        $respuesta.Dispose()
    }
}

function Nuevo-Json($datos) {
    [System.Net.Http.StringContent]::new(
        ($datos | ConvertTo-Json -Compress), [Text.Encoding]::UTF8, 'application/json')
}

function Mostrar-Error($respuesta, [string]$codigoEsperado) {
    if ($respuesta.Status -ne 409 -or $respuesta.Json.status -ne 409 -or
        $respuesta.Json.code -ne $codigoEsperado -or !$respuesta.Json.requestId) {
        throw "Se esperaba HTTP 409 con el código $codigoEsperado."
    }

    $respuesta.Json | ConvertTo-Json -Compress
}

try {
    # Usa un ISBN-13 distinto en cada ejecución y calcula su dígito de control.
    $prefijo = '978' + (Get-Random -Minimum 100000000 -Maximum 1000000000)
    $suma = 0
    for ($i = 0; $i -lt $prefijo.Length; $i++) {
        $peso = if ($i % 2 -eq 0) { 1 } else { 3 }
        $suma += [int]::Parse($prefijo[$i].ToString()) * $peso
    }
    $isbn = $prefijo + ((10 - $suma % 10) % 10)
    $libro = @{ titulo = "Prueba API $isbn"; autor = 'Laboratorio'; precio = 12.50; stock = 1; isbn = $isbn }
    $datosLibro = Nuevo-Json $libro
    try {
        $creado = Convertir-Respuesta ($http.PostAsync("$base/api/libros", $datosLibro).GetAwaiter().GetResult())
    } finally {
        $datosLibro.Dispose()
    }
    if ($creado.Status -ne 201 -or !$creado.Json.libroId) {
        throw "No se registró el libro de prueba. HTTP $($creado.Status)"
    }
    $id = $creado.Json.libroId
    "Libro $id | ISBN $isbn | Stock inicial 1"

    $libro.titulo = "Intento duplicado $isbn"
    $duplicado = Nuevo-Json $libro
    try {
        Mostrar-Error (Convertir-Respuesta ($http.PostAsync("$base/api/libros", $duplicado).GetAwaiter().GetResult())) 'PERSISTENCE_CONFLICT'
    } finally {
        $duplicado.Dispose()
    }

    $datosA = Nuevo-Json @{ clienteId = $ClienteA; libroId = $id; cantidad = 1 }
    $datosB = Nuevo-Json @{ clienteId = $ClienteB; libroId = $id; cantidad = 1 }
    try {
        # Envía ambas solicitudes antes de esperar la respuesta de cualquiera.
        $tareaA = $http.PostAsync("$base/api/compras", $datosA)
        $tareaB = $http.PostAsync("$base/api/compras", $datosB)
        $respuestas = @(
            (Convertir-Respuesta ($tareaA.GetAwaiter().GetResult()))
            (Convertir-Respuesta ($tareaB.GetAwaiter().GetResult()))
        )
    } finally {
        $datosA.Dispose()
        $datosB.Dispose()
    }

    $confirmadas = @($respuestas | Where-Object Status -eq 201)
    $rechazadas = @($respuestas | Where-Object Status -eq 409)
    if ($confirmadas.Count -ne 1 -or $rechazadas.Count -ne 1) {
        throw "Se esperaba una compra 201 y otra 409. Resultados: $($respuestas.Status -join ', ')."
    }
    $pedidoId = $confirmadas[0].Json.pedidoId
    "HTTP 201 | Pedido $pedidoId"
    Mostrar-Error $rechazadas[0] 'INSUFFICIENT_STOCK'

    $estadoLibro = Convertir-Respuesta ($http.GetAsync("$base/api/libros/$id").GetAwaiter().GetResult())
    $estadoPedido = Convertir-Respuesta ($http.GetAsync("$base/api/compras/$pedidoId").GetAwaiter().GetResult())
    if ($estadoLibro.Status -ne 200 -or $estadoLibro.Json.stock -ne 0 -or
        $estadoPedido.Status -ne 200 -or $estadoPedido.Json.unidades -ne 1) {
        throw 'El pedido confirmado y el inventario no coinciden con el resultado esperado.'
    }
    "Verificado: libro $id, stock 0; pedido $pedidoId, una unidad."
} finally {
    $http.Dispose()
}
