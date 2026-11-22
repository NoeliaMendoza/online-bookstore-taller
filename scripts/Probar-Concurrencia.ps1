param(
    [Parameter(Mandatory)]
    [long]$LibroId,
    [long]$ClienteA = 1,
    [long]$ClienteB = 2,
    [string]$UrlBase = 'http://localhost:5064'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http

$url = [uri]($UrlBase.TrimEnd('/') + '/Compras')
$clientes = $ClienteA, $ClienteB
$sesiones = @()

try {
    foreach ($cliente in $clientes) {
        $http = [System.Net.Http.HttpClient]::new()
        $sesion = @{ Http = $http; Cliente = $cliente; Datos = $null }
        $sesiones += $sesion
        $html = $http.GetStringAsync($url).GetAwaiter().GetResult()
        $token = [regex]::Match($html, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
        if (!$token) {
            throw 'No se pudo leer el token del formulario de compra.'
        }

        $campos = [System.Collections.Generic.Dictionary[string,string]]::new()
        $campos.Add('__RequestVerificationToken', $token)
        $campos.Add('ClienteId', [string]$cliente)
        $campos.Add('LibroId', [string]$LibroId)
        $campos.Add('Cantidad', '1')
        $sesion.Datos = [System.Net.Http.FormUrlEncodedContent]::new($campos)
    }

    # Las dos solicitudes se envían antes de esperar cualquiera de las respuestas.
    $solicitudes = foreach ($sesion in $sesiones) {
        $sesion.Http.PostAsync($url, $sesion.Datos)
    }

    $resultados = for ($i = 0; $i -lt $solicitudes.Count; $i++) {
        $respuesta = $solicitudes[$i].GetAwaiter().GetResult()
        try {
            $null = $respuesta.EnsureSuccessStatusCode()
            $html = [System.Net.WebUtility]::HtmlDecode(
                $respuesta.Content.ReadAsStringAsync().GetAwaiter().GetResult())
            $pedido = [regex]::Match($html, 'Pedido #(\d+) confirmado')
            $resultado = if ($pedido.Success) {
                'COMMIT'
            } elseif ($html.Contains('no tiene stock suficiente')) {
                'Rechazada por stock'
            } else {
                throw "Respuesta inesperada para el cliente $($sesiones[$i].Cliente)."
            }

            [pscustomobject]@{
                Cliente = $sesiones[$i].Cliente
                Libro = $LibroId
                Resultado = $resultado
                Pedido = $pedido.Groups[1].Value
            }
        } finally {
            $respuesta.Dispose()
        }
    }

    $resultados | Format-Table
    if (@($resultados | Where-Object Resultado -eq 'COMMIT').Count -ne 1) {
        throw 'Se esperaba una compra confirmada y una rechazada. Usa un libro activo con stock 1.'
    }
} finally {
    foreach ($sesion in $sesiones) {
        if ($null -ne $sesion.Datos) {
            $sesion.Datos.Dispose()
        }
        $sesion.Http.Dispose()
    }
}
