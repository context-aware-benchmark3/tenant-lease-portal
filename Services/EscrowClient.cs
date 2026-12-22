namespace TenantLeasePortal.Services;

public record EscrowDeductionView(string Description, decimal Amount);

public record EscrowStatus(int LeaseId, string Bank, string AccountReference, decimal Held, decimal InterestAccrued, DateTime HeldSince, List<EscrowDeductionView> Deductions);

public class EscrowClient
{
    private readonly HttpClient _http;

    public EscrowClient(HttpClient http) => _http = http;

    public async Task<EscrowStatus?> GetStatusAsync(int leaseId)
    {
        using var response = await _http.GetAsync($"/escrow/{leaseId}");
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }
        return await response.Content.ReadFromJsonAsync<EscrowStatus>();
    }
}
