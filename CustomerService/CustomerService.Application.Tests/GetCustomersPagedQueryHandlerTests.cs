using CustomerService.Application.Features.Customers.Queries.GetPaged;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using Xunit;

namespace CustomerService.Application.Tests;

public sealed class GetCustomersPagedQueryHandlerTests
{
    private sealed class RecordingRepository(params Customer[] customers) : ICustomerRepository
    {
        public int GetAllCalls { get; private set; }
        public bool Exact { get; private set; }
        public (string? NationalId, string? Phone, string? FirstName, string? LastName)? Candidates { get; private set; }

        public Task<IReadOnlyCollection<Customer>> GetAllAsync(CancellationToken cancellationToken)
        {
            GetAllCalls++;
            return Task.FromResult<IReadOnlyCollection<Customer>>(customers);
        }

        public Task<IReadOnlyCollection<Customer>> GetCandidatesAsync(string? nationalId, string? phone, string? firstName, string? lastName, bool exact, CancellationToken cancellationToken)
        {
            Exact = exact;
            Candidates = (nationalId, phone, firstName, lastName);
            return Task.FromResult<IReadOnlyCollection<Customer>>(customers);
        }

        public Task<Customer?> GetByIdAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Customer?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken, bool forceRefresh = false) => throw new NotSupportedException();
        public Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Customer?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Customer?> GetByNameAsync(string firstName, string? lastName, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<PagedResult<Customer>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Customer> UpdateAsync(string id, Customer customer, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    [Fact]
    public async Task A_national_id_lookup_asks_the_repository_for_candidates_instead_of_loading_every_customer()
    {
        var repository = new RecordingRepository(
            new Customer { Id = "1", FirstName = "Ali", LastName = "A", NationalId = "5090036993" },
            new Customer { Id = "2", FirstName = "Sara", LastName = "B", NationalId = "1234567890" });
        var handler = new GetCustomersPagedQueryHandler(repository);

        var result = await handler.Handle(new GetCustomersPagedQuery(1, 10, NationalId: "5090036993", Exact: true), CancellationToken.None);

        Assert.Equal("5090036993", repository.Candidates?.NationalId);
        Assert.True(repository.Exact);
        Assert.Equal(0, repository.GetAllCalls);
        // The exact in-memory filter still runs on the candidates, so a non-matching candidate is dropped.
        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Ali", result.Items.Single().FirstName);
    }
}
