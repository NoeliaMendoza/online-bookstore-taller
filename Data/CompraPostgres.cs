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
            throw new CompraRechazadaException("La cantidad debe ser mayor que cero.");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        long? pedidoId = null;

        try
        {
            await using var pedido = CrearComando("""
                INSERT INTO public.pedidos (cliente_id)
                SELECT cliente_id FROM public.clientes WHERE cliente_id = $1
                RETURNING pedido_id
                """, clienteId);
            if (await pedido.ExecuteScalarAsync(cancellationToken) is not long id)
            {
                throw new CompraRechazadaException("El cliente seleccionado no existe.");
            }
            pedidoId = id;

            await using var descuento = CrearComando("""
                UPDATE public.libros
                SET stock = stock - $1
                WHERE libro_id = $2 AND activo AND stock >= $1
                RETURNING precio
                """, cantidad, libroId);
            if (await descuento.ExecuteScalarAsync(cancellationToken) is not decimal precio)
            {
                throw new CompraRechazadaException("El libro no está disponible o no tiene stock suficiente.");
            }

            await using var detalle = CrearComando("""
                INSERT INTO public.detalle_pedido (pedido_id, libro_id, cantidad, precio_unitario)
                VALUES ($1, $2, $3, $4)
                """, id, libroId, cantidad, precio);
            await detalle.ExecuteNonQueryAsync(cancellationToken);

            if (simularFallo)
            {
                throw new CompraRechazadaException(
                    $"Fallo simulado antes de confirmar el pedido #{id}. Se ejecutó ROLLBACK.");
            }

        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogInformation("ROLLBACK de compra. Pedido {PedidoId}", pedidoId);
            throw;
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("COMMIT del pedido {PedidoId}", pedidoId);
        return pedidoId.Value;

        NpgsqlCommand CrearComando(string sql, params object[] valores)
        {
            var command = new NpgsqlCommand(sql, connection, transaction);
            foreach (var valor in valores)
            {
                command.Parameters.Add(new NpgsqlParameter { Value = valor });
            }
            return command;
        }
    }
}
