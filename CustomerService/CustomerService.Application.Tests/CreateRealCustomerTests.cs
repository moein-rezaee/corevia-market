using CustomerService.Application.Features.RealCustomers.Commands.Create;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.SepidarDB.Helpers;
using Xunit;

namespace CustomerService.Application.Tests;

public sealed class CreateRealCustomerTests
{
    private sealed class CapturingRepository : ICustomerRepository
    {
        public Customer? Created { get; private set; }

        public Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken)
        {
            Created = customer;
            return Task.FromResult(customer with { Id = "1" });
        }

        public Task<Customer?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken) => Task.FromResult<Customer?>(null);
        public Task<Customer?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken, bool forceRefresh = false) => Task.FromResult<Customer?>(null);
        public Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken) => Task.FromResult<Customer?>(null);
        public Task<Customer?> GetByNameAsync(string firstName, string? lastName, CancellationToken cancellationToken) => Task.FromResult<Customer?>(null);
        public Task<IReadOnlyCollection<Customer>> GetAllAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyCollection<Customer>> GetCandidatesAsync(string? nationalId, string? phone, string? firstName, string? lastName, bool exact, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<PagedResult<Customer>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Customer> UpdateAsync(string id, Customer customer, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    [Fact]
    public async Task The_national_id_and_the_address_of_the_order_reach_the_repository()
    {
        var repository = new CapturingRepository();
        var handler = new CreateRealCustomerCommandHandler(repository);

        await handler.Handle(new CreateRealCustomerCommand(
            "رونیکا", "رامشی", "09155068051", null, "0972207120", null, null,
            "خیابان امام ۵ پلاک ۱", "مشهد", "RKH", "9183733798"), CancellationToken.None);

        var created = repository.Created!;
        Assert.Equal("0972207120", created.NationalId);
        var address = Assert.Single(created.Addresses);
        Assert.Equal("خیابان امام ۵ پلاک ۱", address.Address);
        Assert.Equal("مشهد", address.CityName);
        Assert.Equal("9183733798", address.PostalCode);
    }

    [Fact]
    public void Sepidar_text_uses_the_arabic_yeh_and_kaf_and_collapses_spaces()
    {
        Assert.Equal("علي  ك".Replace("  ", " "), SepidarText.ToSepidar(" علی   ک "));
        Assert.Equal("سيد اشكان", SepidarText.ToSepidar("سید اشکان"));
        Assert.Null(SepidarText.ToSepidar(null));
    }
}
