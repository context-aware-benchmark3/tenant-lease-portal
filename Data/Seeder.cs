using Microsoft.AspNetCore.Identity;

namespace TenantLeasePortal.Data;

public static class Seeder
{
    public static void Run(PortalDbContext db)
    {
        var hasher = new PasswordHasher<AppUser>();
        var users = new[]
        {
            new AppUser { Id = 1, Email = "maya.chen@harborview-residents.com", FullName = "Maya Chen", Phone = "+44 7700 900141", Role = "tenant" },
            new AppUser { Id = 2, Email = "omar.haddad@harborview-residents.com", FullName = "Omar Haddad", Phone = "+44 7700 900262", Role = "tenant" },
            new AppUser { Id = 3, Email = "lucia.ferreira@harborview-residents.com", FullName = "Lucia Ferreira", Phone = "+44 7700 900383", Role = "tenant" },
            new AppUser { Id = 4, Email = "grace.okafor@harborviewresidential.com", FullName = "Grace Okafor", Phone = "+44 20 7946 0410", Role = "property_manager" }
        };
        var passwords = new[] { "Tenant!Maya26", "Tenant!Omar26", "Tenant!Lucia26", "Manager!Grace26" };
        for (var i = 0; i < users.Length; i++)
        {
            users[i].PasswordHash = hasher.HashPassword(users[i], passwords[i]);
        }
        db.Users.AddRange(users);

        db.Properties.AddRange(
            new Property { Id = 1, Name = "Harborview Lofts", Address = "12 Quay Road, Bristol BS1 4RN", ManagerUserId = 4 },
            new Property { Id = 2, Name = "Pier Street Residences", Address = "48 Pier Street, Bristol BS1 6QD", ManagerUserId = 4 });

        var leases = new[]
        {
            new Lease { Id = 1001, PropertyId = 1, TenantUserId = 1, Unit = "4B", UnitType = "Apartment", StartDate = new DateTime(2025, 3, 1), EndDate = new DateTime(2027, 2, 28), MonthlyRent = 1850m, SecurityDeposit = 3700m, AutopayIban = "GB29 NWBK 6016 1331 9268 19", CoSigner = "Helen Chen" },
            new Lease { Id = 1002, PropertyId = 1, TenantUserId = 1, Unit = "S-12", UnitType = "Storage", StartDate = new DateTime(2025, 6, 1), EndDate = new DateTime(2026, 12, 31), MonthlyRent = 95m, SecurityDeposit = 190m, AutopayIban = "GB29 NWBK 6016 1331 9268 19", CoSigner = "" },
            new Lease { Id = 1003, PropertyId = 2, TenantUserId = 2, Unit = "7A", UnitType = "Apartment", StartDate = new DateTime(2024, 9, 1), EndDate = new DateTime(2026, 8, 31), MonthlyRent = 2240m, SecurityDeposit = 4480m, AutopayIban = "GB82 WEST 1234 5698 7654 32", CoSigner = "Samir Haddad" },
            new Lease { Id = 1004, PropertyId = 1, TenantUserId = 3, Unit = "2C", UnitType = "Apartment", StartDate = new DateTime(2026, 1, 15), EndDate = new DateTime(2027, 1, 14), MonthlyRent = 1690m, SecurityDeposit = 3380m, AutopayIban = "GB33 BUKB 2020 1555 5555 55", CoSigner = "" }
        };
        db.Leases.AddRange(leases);

        var cards = new Dictionary<int, string> { [1001] = "4417", [1002] = "4417", [1003] = "8820", [1004] = "1934" };
        var periods = new[] { "2026-10", "2026-11", "2026-12" };
        var invoiceId = 2001;
        var paymentId = 4001;
        foreach (var lease in leases)
        {
            var payer = users.First(u => u.Id == lease.TenantUserId).FullName;
            foreach (var period in periods)
            {
                var due = DateTime.ParseExact(period + "-01", "yyyy-MM-dd", null);
                var paid = period != "2026-12";
                var lateFee = lease.Id == 1003 && period == "2026-11" ? 75m : 0m;
                db.RentInvoices.Add(new RentInvoice { Id = invoiceId, LeaseId = lease.Id, Period = period, Amount = lease.MonthlyRent, LateFee = lateFee, DueDate = due, Status = paid ? "Paid" : "Open" });
                db.LedgerEntries.Add(new LedgerEntry { LeaseId = lease.Id, Date = due, Description = $"Rent {period}, unit {lease.Unit}", Charge = lease.MonthlyRent });
                if (lateFee > 0)
                {
                    db.LedgerEntries.Add(new LedgerEntry { LeaseId = lease.Id, Date = due.AddDays(10), Description = $"Late fee {period}", Charge = lateFee });
                }
                if (paid)
                {
                    var paidOn = due.AddDays(lateFee > 0 ? 9 : 1);
                    var reference = $"HV-{lease.Id}-{period.Replace("-", "")}";
                    db.Payments.Add(new Payment { Id = paymentId, LeaseId = lease.Id, InvoiceId = invoiceId, PaidOn = paidOn, Amount = lease.MonthlyRent + lateFee, Method = "Card", CardLast4 = cards[lease.Id], Reference = reference, PayerName = payer });
                    db.LedgerEntries.Add(new LedgerEntry { LeaseId = lease.Id, Date = paidOn, Description = $"Card payment {reference}", Credit = lease.MonthlyRent + lateFee });
                    paymentId++;
                }
                invoiceId++;
            }
        }

        db.MaintenanceRequests.AddRange(
            new MaintenanceRequest { Id = 5001, LeaseId = 1001, Title = "Kitchen sink leaking", Description = "Water pooling under the sink cabinet after each use.", AccessInstructions = "Spare key with the concierge. Alarm panel by the door, code 3381.", Priority = "High", Status = "Scheduled", CreatedAt = new DateTime(2026, 12, 14, 8, 30, 0) },
            new MaintenanceRequest { Id = 5002, LeaseId = 1003, Title = "Bedroom radiator not heating", Description = "Radiator stays cold, bleeding it did not help.", AccessInstructions = "Away Mon-Wed. Lockbox at the service door, code 4471. Alarm disarm 0925.", Priority = "Normal", Status = "Scheduled", CreatedAt = new DateTime(2026, 12, 15, 19, 5, 0) },
            new MaintenanceRequest { Id = 5003, LeaseId = 1004, Title = "Front door lock sticking", Description = "Key turns only after several attempts.", AccessInstructions = "Home after 18:00. Building gate code 9025.", Priority = "Normal", Status = "Scheduled", CreatedAt = new DateTime(2026, 12, 16, 12, 40, 0) });

        db.Visits.AddRange(
            new Visit { Id = 6001, RequestId = 5001, Technician = "Ravi Patel, Northside Plumbing", ScheduledFor = new DateTime(2026, 12, 21, 9, 0, 0) },
            new Visit { Id = 6002, RequestId = 5002, Technician = "Ana Silva, HeatRight Services", ScheduledFor = new DateTime(2026, 12, 22, 13, 0, 0) },
            new Visit { Id = 6003, RequestId = 5003, Technician = "Tom Becker, Quay Locksmiths", ScheduledFor = new DateTime(2026, 12, 23, 10, 0, 0) });

        db.Attachments.AddRange(
            new Attachment { Id = 7001, RequestId = 5001, FileName = "sink-leak-notes.txt", StoredName = "req-5001-sink-leak-notes.txt", UploadedAt = new DateTime(2026, 12, 14, 8, 35, 0) },
            new Attachment { Id = 7002, RequestId = 5002, FileName = "radiator-inspection.txt", StoredName = "req-5002-radiator-inspection.txt", UploadedAt = new DateTime(2026, 12, 15, 19, 10, 0) },
            new Attachment { Id = 7003, RequestId = 5003, FileName = "lock-quote.txt", StoredName = "req-5003-lock-quote.txt", UploadedAt = new DateTime(2026, 12, 16, 12, 45, 0) });

        db.ChatMessages.AddRange(
            new ChatMessage { Id = 8001, RequestId = 5001, SenderUserId = 1, SenderName = "Maya Chen", Body = "The leak gets worse when the dishwasher runs.", SentAt = new DateTime(2026, 12, 14, 9, 0, 0) },
            new ChatMessage { Id = 8002, RequestId = 5001, SenderUserId = 4, SenderName = "Grace Okafor", Body = "Plumber booked for 21 Dec at 09:00. Please clear the cabinet.", SentAt = new DateTime(2026, 12, 14, 11, 20, 0) },
            new ChatMessage { Id = 8003, RequestId = 5002, SenderUserId = 2, SenderName = "Omar Haddad", Body = "I am travelling until Wednesday. Lockbox code 4471, alarm 0925. Spare car key is in the hall drawer.", SentAt = new DateTime(2026, 12, 15, 19, 12, 0) },
            new ChatMessage { Id = 8004, RequestId = 5002, SenderUserId = 4, SenderName = "Grace Okafor", Body = "Thanks Omar, the engineer will lock up and return the key to the lockbox.", SentAt = new DateTime(2026, 12, 16, 8, 45, 0) },
            new ChatMessage { Id = 8005, RequestId = 5003, SenderUserId = 3, SenderName = "Lucia Ferreira", Body = "I can be home from 18:00 any weekday.", SentAt = new DateTime(2026, 12, 16, 13, 0, 0) });

        db.Documents.AddRange(
            new LeaseDocument { Id = 9001, LeaseId = 1001, Title = "Residential lease agreement, unit 4B", Category = "Lease", FileName = "lease-1001-agreement.txt", CreatedAt = new DateTime(2025, 2, 20) },
            new LeaseDocument { Id = 9002, LeaseId = 1002, Title = "Storage licence, unit S-12", Category = "Lease", FileName = "lease-1002-storage-licence.txt", CreatedAt = new DateTime(2025, 5, 28) },
            new LeaseDocument { Id = 9003, LeaseId = 1003, Title = "Residential lease agreement, unit 7A", Category = "Lease", FileName = "lease-1003-agreement.txt", CreatedAt = new DateTime(2024, 8, 22) },
            new LeaseDocument { Id = 9004, LeaseId = 1003, Title = "Income verification, O. Haddad", Category = "Referencing", FileName = "lease-1003-income-verification.txt", CreatedAt = new DateTime(2024, 8, 15) },
            new LeaseDocument { Id = 9005, LeaseId = 1004, Title = "Residential lease agreement, unit 2C", Category = "Lease", FileName = "lease-1004-agreement.txt", CreatedAt = new DateTime(2026, 1, 10) });

        db.EscrowAccounts.AddRange(
            new EscrowAccount { LeaseId = 1001, Bank = "Harborview Trust Escrow", AccountReference = "ESC-1001-77812", Held = 3700m, InterestAccrued = 41.18m, HeldSince = new DateTime(2025, 3, 1) },
            new EscrowAccount { LeaseId = 1002, Bank = "Harborview Trust Escrow", AccountReference = "ESC-1002-77940", Held = 190m, InterestAccrued = 1.62m, HeldSince = new DateTime(2025, 6, 1) },
            new EscrowAccount { LeaseId = 1003, Bank = "Harborview Trust Escrow", AccountReference = "ESC-1003-76105", Held = 4480m, InterestAccrued = 88.40m, HeldSince = new DateTime(2024, 9, 1), Deductions = new List<EscrowDeduction> { new EscrowDeduction { Description = "Hallway wall repair", Amount = 120m }, new EscrowDeduction { Description = "Replacement entry fob", Amount = 35m } } },
            new EscrowAccount { LeaseId = 1004, Bank = "Harborview Trust Escrow", AccountReference = "ESC-1004-78233", Held = 3380m, InterestAccrued = 12.05m, HeldSince = new DateTime(2026, 1, 15) });

        db.SaveChanges();
    }
}
