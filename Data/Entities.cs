namespace TenantLeasePortal.Data;

public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Role { get; set; } = "tenant";
    public string PasswordHash { get; set; } = "";
}

public class Property
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public int ManagerUserId { get; set; }
    public AppUser? Manager { get; set; }
}

public class Lease
{
    public int Id { get; set; }
    public int PropertyId { get; set; }
    public Property? Property { get; set; }
    public int TenantUserId { get; set; }
    public AppUser? Tenant { get; set; }
    public string Unit { get; set; } = "";
    public string UnitType { get; set; } = "Apartment";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal SecurityDeposit { get; set; }
    public string AutopayIban { get; set; } = "";
    public string CoSigner { get; set; } = "";
    public string Status { get; set; } = "Active";
}

public class RentInvoice
{
    public int Id { get; set; }
    public int LeaseId { get; set; }
    public string Period { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal LateFee { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "Open";
}

public class LedgerEntry
{
    public int Id { get; set; }
    public int LeaseId { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = "";
    public decimal Charge { get; set; }
    public decimal Credit { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public int LeaseId { get; set; }
    public int InvoiceId { get; set; }
    public DateTime PaidOn { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "";
    public string CardLast4 { get; set; } = "";
    public string Reference { get; set; } = "";
    public string PayerName { get; set; } = "";
}

public class MaintenanceRequest
{
    public int Id { get; set; }
    public int LeaseId { get; set; }
    public Lease? Lease { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string AccessInstructions { get; set; } = "";
    public string Priority { get; set; } = "Normal";
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; }
    public List<Visit> Visits { get; set; } = new();
}

public class Visit
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public MaintenanceRequest? Request { get; set; }
    public string Technician { get; set; } = "";
    public DateTime ScheduledFor { get; set; }
    public string Status { get; set; } = "Scheduled";
}

public class Attachment
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public string FileName { get; set; } = "";
    public string StoredName { get; set; } = "";
    public string ContentType { get; set; } = "text/plain";
    public DateTime UploadedAt { get; set; }
}

public class ChatMessage
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public int SenderUserId { get; set; }
    public string SenderName { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime SentAt { get; set; }
}

public class LeaseDocument
{
    public int Id { get; set; }
    public int LeaseId { get; set; }
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string FileName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class StatementJob
{
    public int Id { get; set; }
    public int RequestedByUserId { get; set; }
    public int LeaseId { get; set; }
    public int Year { get; set; }
    public string Status { get; set; } = "Queued";
    public string FileName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class EscrowAccount
{
    public int Id { get; set; }
    public int LeaseId { get; set; }
    public string Bank { get; set; } = "";
    public string AccountReference { get; set; } = "";
    public decimal Held { get; set; }
    public decimal InterestAccrued { get; set; }
    public DateTime HeldSince { get; set; }
    public List<EscrowDeduction> Deductions { get; set; } = new();
}

public class EscrowDeduction
{
    public int Id { get; set; }
    public int EscrowAccountId { get; set; }
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
}
