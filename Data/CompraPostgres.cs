using Npgsql;
using OnlineBookstore.Services;

namespace OnlineBookstore.Data;

public sealed class CompraPostgres(NpgsqlDataSource dataSource, ILogger<CompraPostgres> logger) : ICompraTransaccional
{
    public async Task<long> ComprarAsync(long clienteId, long libroId, int cantidad, bool simularFallo,
        CancellationToken cancellationToken)
    {
        if (cantidad <= 0)
        {
            throw new CompraRechazadaException(MotivoRechazoCompra.CantidadInvalida, "La cantidad debe ser mayor que cero.");
        }

        // Las tres escrituras comparten conexión y transacción.
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        long? pedidoId = null;

        try
        {
            // INSERT ... SELECT crea el pedido solo si existe el cliente.
            // RETURNING entrega el ID que se usará al insertar el detalle.
            await using var pedido = CrearComando("""
                INSERT INTO public.pedidos (cliente_id)
                SELECT cliente_id FROM public.clientes WHERE cliente_id = $1
                RETURNING pedido_id
                """, clienteId);
            if (await pedido.ExecuteScalarAsync(cancellationToken) is not long id)
            {
                throw new CompraRechazadaException(MotivoRechazoCompra.ClienteInexistente, "El cliente seleccionado no existe.");
            }
            pedidoId = id;

            // $1 es la cantidad y $2 es el ID del libro. Verificar y descontar en el
            // mismo UPDATE evita que dos compras utilicen el mismo stock.
            // Con READ COMMITTED, si otra compra modifica la fila, PostgreSQL espera
            // y vuelve a evaluar la condición de stock.
            await using var descuento = CrearComando("""
                UPDATE public.libros
                SET stock = stock - $1
                WHERE libro_id = $2 AND activo AND stock >= $1
                RETURNING precio
                """, cantidad, libroId);
            // Si el UPDATE afecta cero filas, RETURNING no devuelve un precio.
            if (await descuento.ExecuteScalarAsync(cancellationToken) is not decimal precio)
            {
                // Si el descuento falla, distingue un ID inexistente de un conflicto de disponibilidad.
                await using var disponibilidad = CrearComando(
                    "SELECT activo FROM public.libros WHERE libro_id = $1", libroId);
                var motivo = await disponibilidad.ExecuteScalarAsync(cancellationToken) switch
                {
                    true => MotivoRechazoCompra.StockInsuficiente,
                    false => MotivoRechazoCompra.LibroInactivo,
                    _ => MotivoRechazoCompra.LibroInexistente
                };
                var mensaje = motivo == MotivoRechazoCompra.LibroInexistente
                    ? "El libro seleccionado no existe."
                    : "El libro no está disponible o no tiene stock suficiente.";
                throw new CompraRechazadaException(motivo, mensaje, id);
            }

            // El detalle guarda el precio de esta compra para que el historial
            // conserve el importe aunque cambie el precio del catálogo.
            await using var detalle = CrearComando("""
                INSERT INTO public.detalle_pedido (pedido_id, libro_id, cantidad, precio_unitario)
                VALUES ($1, $2, $3, $4)
                """, id, libroId, cantidad, precio);
            await detalle.ExecuteNonQueryAsync(cancellationToken);

            // Provoca el fallo después de las tres escrituras y antes de confirmar.
            if (simularFallo)
            {
                throw new CompraRechazadaException(
                    MotivoRechazoCompra.FalloSimulado, $"Fallo simulado antes de confirmar el pedido #{id}. Se ejecutó ROLLBACK.", id);
            }

        }
        catch (Exception errorCompra)
        {
            try
            {
                // Intenta revertir incluso si la solicitud HTTP ya fue cancelada.
                await transaction.RollbackAsync(CancellationToken.None);
                logger.LogInformation("ROLLBACK de compra. Pedido {PedidoId}", pedidoId);
            }
            catch (Exception errorRollback)
            {
                logger.LogWarning(errorRollback,
                    "No se pudo confirmar el ROLLBACK del pedido {PedidoId}. Fallo original: {TipoError}",
                    pedidoId, errorCompra.GetType().Name);

                // Evita responder que hubo un ROLLBACK confirmado si se perdió la conexión.
                if (errorCompra is CompraRechazadaException)
                {
                    throw new ReversionCompraNoConfirmadaException(errorRollback);
                }
            }

            throw;
        }

        // El pedido solo se devuelve al servicio después de confirmar las escrituras.
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("COMMIT del pedido {PedidoId}", pedidoId);
        return pedidoId.Value;

        NpgsqlCommand CrearComando(string sql, params object[] valores)
        {
            // Los parámetros se agregan en orden, correspondiente a $1, $2, etc.
            var command = new NpgsqlCommand(sql, connection, transaction);
            foreach (var valor in valores)
            {
                command.Parameters.Add(new NpgsqlParameter { Value = valor });
            }
            return command;
        }
    }
}
