using System;
using System.Linq;
using BusinessIdExtension.Core;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using CustomerService.Infrastructure.Sepidar.Helpers;
using ErrorHandling.Core.Exceptions;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CustomerService.Infrastructure.Sepidar;

internal sealed class SepidarCustomerPhoneRepository : ICustomerPhoneRepository
{
    private readonly SepidarDataCache _dataCache;

    public SepidarCustomerPhoneRepository(SepidarDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<CustomerPhone>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await FlattenAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<CustomerPhone>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var phones = await FlattenAsync(cancellationToken).ConfigureAwait(false);
        var total = phones.Count;
        var items = phones.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<CustomerPhone>(items, pageNumber, pageSize, total);
    }

    public async Task<CustomerPhone?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var phones = await FlattenAsync(cancellationToken).ConfigureAwait(false);
        var idStr = id.ToString();
        return phones.FirstOrDefault(p => string.Equals(p.Id, idStr, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<CustomerPhone> CreateAsync(CustomerPhone phone, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phone.CustomerId))
        {
            throw new BadRequestException("Customer id is required for phone creation.", "phone_customer_id_required");
        }

        var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
        var customer = customers.FirstOrDefault(c => string.Equals(c.Id, phone.CustomerId, StringComparison.OrdinalIgnoreCase));
        if (customer is null)
        {
            throw new NotFoundException($"Customer '{phone.CustomerId}' not found.");
        }

        if (!string.IsNullOrWhiteSpace(customer.PhoneNumber) || customer.Phones.Any())
        {
            throw new BadRequestException("برای این مشتری قبلاً شماره همراه ثبت شده است. لطفاً از اندپوینت ویرایش استفاده کنید.", "customer_phone_already_exists");
        }

        var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customer.Id);
        if (customerProviderId is null)
        {
            throw new BadRequestException("Customer identifier is missing for Sepidar update.", "customer_numeric_id_missing");
        }

        var normalizedNumber = phone.Number?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedNumber))
        {
            throw new BadRequestException("Phone number is required.", "phone_number_required");
        }

        var primaryId = !string.IsNullOrWhiteSpace(phone.Id)
            ? phone.Id!
            : DerivePrimaryPhoneId(customer);

        var updatedCustomer = customer with
        {
            PhoneNumber = normalizedNumber,
            Phones = new[]
            {
                new CustomerPhone
                {
                    Id = string.IsNullOrWhiteSpace(primaryId) ? Guid.NewGuid().ToString() : primaryId,
                    CustomerId = customer.Id,
                    Number = normalizedNumber,
                    IsPrimary = phone.IsPrimary,
                    Description = phone.Description,
                    Type = phone.Type
                }
            }
        };

        var savedCustomer = await _dataCache.UpdateCustomerAsync(customerProviderId.Value, updatedCustomer, cancellationToken).ConfigureAwait(false);
        var savedPhone = savedCustomer.Phones.FirstOrDefault() ?? new CustomerPhone
        {
            CustomerId = customer.Id,
            Number = normalizedNumber,
            IsPrimary = phone.IsPrimary,
            Description = phone.Description,
            Type = phone.Type
        };

        return savedPhone;
    }

    public async Task<CustomerPhone> UpdateAsync(Guid id, CustomerPhone phone, CancellationToken cancellationToken)
    {
        var idStr = id.ToString();
        var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);
        var customer = customers.FirstOrDefault(c =>
            c.Phones.Any(p => string.Equals(p.Id, idStr, StringComparison.OrdinalIgnoreCase))
            || string.Equals(DerivePrimaryPhoneId(c), idStr, StringComparison.OrdinalIgnoreCase));

        if (customer is null)
        {
            throw new NotFoundException($"Phone '{id}' not found.");
        }

        var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customer.Id);
        if (customerProviderId is null)
        {
            throw new BadRequestException("Customer identifier is missing for Sepidar update.", "customer_numeric_id_missing");
        }

        var normalizedNumber = phone.Number?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedNumber))
        {
            throw new BadRequestException("Phone number is required.", "phone_number_required");
        }

        var currentPhone = customer.Phones.FirstOrDefault(p => string.Equals(p.Id, idStr, StringComparison.OrdinalIgnoreCase));
        currentPhone ??= customer.Phones.FirstOrDefault();

        var updatedPhone = (currentPhone ?? new CustomerPhone
        {
            Id = string.IsNullOrWhiteSpace(phone.Id) ? idStr : phone.Id!,
            CustomerId = customer.Id
        }) with
        {
            Number = normalizedNumber,
            IsPrimary = phone.IsPrimary,
            Description = phone.Description,
            Type = phone.Type
        };

        var updatedCustomer = customer with
        {
            PhoneNumber = normalizedNumber,
            Phones = new[] { updatedPhone }
        };

        var savedCustomer = await _dataCache.UpdateCustomerAsync(customerProviderId.Value, updatedCustomer, cancellationToken).ConfigureAwait(false);
        var savedPhone = savedCustomer.Phones.FirstOrDefault() ?? updatedPhone;
        return savedPhone;
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromException(new BadRequestException("Phone deletion is not supported yet.", "phone_deletion_not_supported"));

    private static string DerivePrimaryPhoneId(Customer customer)
    {
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customer.Id);
        if (providerId is null)
        {
            return string.Empty;
        }

        var phoneIdSeed = Math.Abs(providerId.Value * 100 + 1);
        return SepidarBusinessId.Phone(phoneIdSeed);
    }

    private async Task<IReadOnlyCollection<CustomerPhone>> FlattenAsync(CancellationToken cancellationToken)
    {
        var customers = await _dataCache.GetCustomersAsync(cancellationToken).ConfigureAwait(false);

        var phones = customers
            .SelectMany(customer => customer.Phones.Select(phone => phone with
            {
                CustomerId = customer.Id
            }))
            .ToArray();

        return phones;
    }
}
