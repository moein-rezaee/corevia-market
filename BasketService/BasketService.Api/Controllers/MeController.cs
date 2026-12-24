using System.Security.Claims;
using System.Collections.Concurrent;
using BasketService.Api.Contracts.Me;
using BasketService.Application.Features.Baskets.Commands.AddItem;
using BasketService.Application.Features.Baskets.Commands.ApplyCoupon;
using BasketService.Application.Features.Baskets.Commands.Clear;
using BasketService.Application.Features.Baskets.Commands.RemoveItem;
using BasketService.Application.Features.Baskets.Commands.SetAddress;
using BasketService.Application.Features.Baskets.Commands.SetDeliveryMethod;
using BasketService.Application.Features.Baskets.Commands.SetPaymentMethod;
using BasketService.Application.Features.Baskets.Commands.UpdateItem;
using BasketService.Application.Features.Baskets.Commands.Checkout;
using BasketService.Application.Features.Baskets.Commands.MergeGuestBasket;
using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Queries.GetCurrent;
using ErrorHandling.Core.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BasketService.Api.Controllers;

[ApiController]
[Route("v1/api/Me/Basket")]
[Authorize(Policy = "BasketSelf")]
public sealed class MeController : ControllerBase
{
    private readonly IMediator _mediator;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _userMutationLocks = new();
    private static readonly TimeSpan MutationLockTimeout = TimeSpan.FromSeconds(8);

    public MeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpDelete]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(new ClearBasketCommand(userId), cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBasket(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(new GetCurrentBasketQuery(userId), cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("Items")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddItem([FromBody] MeBasketItemRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new AddBasketItemCommand(
            userId,
            request.ItemId,
            request.SaleTypeId,
            request.UnitId,
            request.Quantity);

        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPut("Items/{id:guid}")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateItem(Guid id, [FromBody] MeBasketItemUpdateRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new UpdateBasketItemCommand(
            userId,
            id,
            request.Quantity);

        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpDelete("Items/{id:guid}")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveItem(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new RemoveBasketItemCommand(userId, id);
        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("ApplyCoupon")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ApplyCoupon([FromBody] MeBasketCouponRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new ApplyCouponCommand(userId, request.CouponCode);
        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("SetAddress")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetAddress([FromBody] MeBasketAddressRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new SetAddressCommand(userId, request.AddressId);
        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("SetDeliveryMethod")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetDeliveryMethod([FromBody] MeBasketDeliveryMethodRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new SetDeliveryMethodCommand(userId, request.DeliveryMethod);
        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("SetPaymentMethod")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetPaymentMethod([FromBody] MeBasketPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new SetPaymentMethodCommand(userId, request.PaymentMethod);
        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("Checkout")]
    [ProducesResponseType(typeof(BasketCheckoutResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Checkout([FromBody] MeBasketCheckoutRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var phoneNumber = User.FindFirstValue("phone");
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new CheckoutBasketCommand(
            userId,
            phoneNumber,
            request.DeliveryMethod,
            request.PaymentMethod,
            request.ReturnUrl,
            request.CallbackUrl);
        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("Merge")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> MergeGuestBasket([FromBody] MeBasketMergeRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var guestItems = (request?.GuestBasketItems ?? Array.Empty<MeBasketMergeItemRequest>())
            .Select(item => new GuestBasketItemRequest(
                item.ItemId,
                item.SaleTypeId,
                item.UnitId,
                item.Quantity))
            .ToList();

        var command = new MergeGuestBasketCommand(userId, guestItems);
        var result = await RunLockedMutationAsync(
            userId,
            () => _mediator.Send(command, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private static async Task<T> RunLockedMutationAsync<T>(
        string userId,
        Func<Task<T>> action,
        CancellationToken cancellationToken)
    {
        var semaphore = _userMutationLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
        using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        waitCts.CancelAfter(MutationLockTimeout);
        try
        {
            await semaphore.WaitAsync(waitCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw new ConflictException(
                "یک عملیات دیگر روی سبد خرید در حال انجام است. لطفاً چند لحظه بعد دوباره تلاش کنید.",
                "BasketMutationInProgress");
        }

        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "یک عملیات همزمان روی سبد خرید رخ داد. لطفاً دوباره تلاش کنید.",
                "BasketMutationInProgress");
        }
        finally
        {
            semaphore.Release();
        }
    }
}
