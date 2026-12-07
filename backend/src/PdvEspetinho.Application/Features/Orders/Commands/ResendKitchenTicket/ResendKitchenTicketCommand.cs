using FluentResults;
using MediatR;

namespace PdvEspetinho.Application.Features.Orders.Commands.ResendKitchenTicket;

public record ResendKitchenTicketCommand(Guid OrderId) : IRequest<Result>;
