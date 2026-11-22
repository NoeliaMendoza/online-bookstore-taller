using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;

namespace OnlineBookstore.Data;

public sealed class ClientesPostgres(NpgsqlDataSource dataSource)
{
    public async Task<IReadOnlyList<SelectListItem>> ListarAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT cliente_id, nombre FROM public.clientes ORDER BY nombre, cliente_id");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var clientes = new List<SelectListItem>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetInt64(0).ToString();
            clientes.Add(new SelectListItem($"{reader.GetString(1)} (#{id})", id));
        }

        return clientes;
    }
}
