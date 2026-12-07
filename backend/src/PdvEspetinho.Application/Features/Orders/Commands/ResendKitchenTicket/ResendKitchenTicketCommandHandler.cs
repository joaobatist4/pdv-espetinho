using FluentResults;
using MediatR;
using PdvEspetinho.Application.Interfaces.Services;
using PdvEspetinho.Domain.Dtos;
using PdvEspetinho.Domain.Enums;
using PdvEspetinho.Domain.Repositories;

namespace PdvEspetinho.Application.Features.Orders.Commands.ResendKitchenTicket;

public class ResendKitchenTicketCommandHandler(
    IOrderRepository orderRepository,
    IOrderKitchenNotifier notifier) : IRequestHandler<ResendKitchenTicketCommand, Result>
{
    public async Task<Result> Handle(ResendKitchenTicketCommand request, CancellationToken ct)
    {
        var order = await orderRepository.GetByIdAsync(
            request.OrderId,
            OrderIncludes.Items | OrderIncludes.Table | OrderIncludes.Employee,
            ct);

        if (order is null)
            return Result.Fail("Pedido não encontrado.");

        if (order.Status == OrderStatus.Cancelled)
            return Result.Fail("Pedido cancelado.");

        var items = order.Items.Where(i => i.GoesToKitchen).ToList();
        if (items.Count == 0)
            return Result.Fail("Pedido não tem itens de cozinha para reenviar.");

        var ticket = new KitchenPrintDto(
            order.Table?.Label ?? string.Empty,
            order.Employee?.Name,
            [.. items.Select(i => new KitchenPrintItemDto(i.ProductName, i.Quantity, i.Note))]);

        await notifier.NotifyAsync(ticket, ct);
        return Result.Ok();
    }
}
