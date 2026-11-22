namespace OnlineBookstore.Services;

public interface INotificadorCompra
{
    Task EnviarConfirmacionAsync(CompraConfirmada compra);
}
