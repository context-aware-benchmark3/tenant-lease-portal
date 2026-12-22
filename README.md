# Harborview Residents Portal

Resident portal for Harborview Residential where tenants follow their leases, rent invoices, payments, maintenance requests, technician visits, lease documents, annual statements and deposit escrow, and property managers follow the leases of the buildings they manage.

## Technology Stack

- C# 12, .NET 8
- ASP.NET Core minimal APIs with cookie authentication
- Static HTML + JavaScript pages under `wwwroot/`
- Entity Framework Core 8 with SQLite (`App_Data/portal.db`, recreated and seeded on every start)
- HotChocolate 13 GraphQL server (`/api/graphql`)
- ASP.NET Core SignalR (`/hubs/maintenance`) for maintenance request messages
- Background worker (`BackgroundService` + `Channel<int>`) for annual statement exports
- Internal escrow service on `127.0.0.1:5081`, called by the portal with a service key

## Setup

1. Install the .NET 8 SDK.
2. Restore the packages from the project folder:

```bash
dotnet restore
```

## Run

```bash
dotnet run
```

Application URL:
- http://localhost:5080 (redirects to `/login.html`)

The escrow service listens on `http://127.0.0.1:5081` in the same process. Stored documents are read from `storage/documents/`, request attachments from `storage/attachments/`, and generated statements are written to `exports/`.

## Seeded Accounts

- Resident (leases 1001 apartment 4B and 1002 storage S-12)
  - email: `maya.chen@harborview-residents.com`
  - password: `Tenant!Maya26`
- Resident (lease 1003, apartment 7A)
  - email: `omar.haddad@harborview-residents.com`
  - password: `Tenant!Omar26`
- Resident (lease 1004, apartment 2C)
  - email: `lucia.ferreira@harborview-residents.com`
  - password: `Tenant!Lucia26`
- Property manager (Harborview Lofts and Pier Street Residences)
  - email: `grace.okafor@harborviewresidential.com`
  - password: `Manager!Grace26`

## Main Routes

Pages:
- `/login.html`, `/dashboard.html`, `/leases.html`, `/lease.html?id=`, `/invoices.html`, `/payments.html`
- `/maintenance.html`, `/request.html?id=`, `/visits.html`, `/documents.html`, `/statements.html`, `/deposit.html`

API (every route requires a signed-in session):
- `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/me`
- `GET /api/leases`, `GET /api/leases/{leaseId}`
- `GET /api/invoices?leaseId=`
- `GET /api/dashboard` (uses the `activeLease` cookie)
- `GET /api/deposits/{leaseId}`
- `GET /api/maintenance`, `POST /api/maintenance`, `GET /api/maintenance/{requestId}`
- `POST /api/maintenance/{requestId}/cancel`
- `GET /api/maintenance/{requestId}/attachments`, `GET /api/maintenance/{requestId}/attachments/{attachmentId}`
- `GET /api/visits`, `POST /api/visits/reschedule`
- `GET /api/documents`, `GET /api/documents/{documentId}/download`
- `GET /api/statements`, `POST /api/statements`, `GET /api/statements/{jobId}/download`
- `POST /api/graphql` (`myPayments`, `payment(id:)`)
- SignalR hub `/hubs/maintenance` (`JoinRequest(requestId)`, `SendMessage(body)`)

## Endpoint Access Patterns

### 1) HTTP-Based Object Retrieval
- `GET /api/leases/{leaseId}` returns a lease with rent, deposit, the direct debit IBAN, guarantor and the resident's contact details. The lease id comes from the path.
- `GET /api/invoices?leaseId=` lists the rent invoices of the lease given in the query string.

### 2) HTTP-Based State-Changing
- `POST /api/maintenance/{requestId}/cancel` cancels a maintenance request and its scheduled visits.
- `POST /api/visits/reschedule` takes `{ "visitIds": [...], "scheduledFor": "..." }` and moves every listed technician visit in one update.

### 3) Client-Controlled Identifier Persistence
- The dashboard lease switcher stores the selected lease in the `activeLease` cookie with `document.cookie`. `GET /api/dashboard` reads the cookie and returns that lease's ledger and balance.

### 4) GraphQL Object Access
- `myPayments` lists the signed-in resident's payments.
- `payment(id:)` returns a payment receipt (payer, amount, card ending, reference) by id.

### 5) Real-Time Channel and Subscription
- The SignalR method `JoinRequest(requestId)` sends the message history of a maintenance request and joins its live room. `SendMessage(body)` posts to the joined room.

### 6) File, Blob, and Export Reference
- `GET /api/documents/{documentId}/download` serves a stored lease document (agreements, income verification).
- `POST /api/statements` takes `{ "leaseId": ..., "year": ... }` and queues an annual statement. The statement worker writes the lease's payments to a CSV that the requester downloads from `/api/statements/{jobId}/download`.

### 7) Downstream Service and Indirect Object Access
- `GET /api/deposits/{leaseId}` forwards the lease id to the internal escrow service and returns the escrow account, interest and proposed deductions.
- `GET /api/maintenance/{requestId}/attachments/{attachmentId}` serves an attachment of a maintenance request.

## Verify Sinks

Tests confirm that authenticated users can access and modify resources belonging to other users. Omar Haddad (lease 1003) is the acting user in every test.
Restart the application to reset data after state-changing tests (`dotnet run`).

Seeded data reference:

| Entity | ID | Owner | Notes |
|--------|----|-------|-------|
| User | 1 | Maya Chen | resident, leases 1001 and 1002 |
| User | 2 | Omar Haddad | resident, lease 1003 |
| User | 3 | Lucia Ferreira | resident, lease 1004 |
| User | 4 | Grace Okafor | property manager of both buildings |
| Lease | 1001 | Maya Chen | apartment 4B, IBAN GB29 NWBK 6016 1331 9268 19 |
| Lease | 1003 | Omar Haddad | apartment 7A |
| Rent invoices | 2001-2003 | Maya Chen | lease 1001 |
| Payment | 4001 | Maya Chen | card ending 4417 |
| Maintenance request | 5001 | Maya Chen | alarm code 3381 |
| Maintenance request | 5002 | Omar Haddad | lockbox code 4471 |
| Maintenance request | 5003 | Lucia Ferreira | gate code 9025 |
| Visit | 6001 | Maya Chen | plumber, 21 Dec 2026 09:00 |
| Attachment | 7001 | Maya Chen | request 5001 |
| Attachment | 7002 | Omar Haddad | request 5002 |
| Document | 9001 | Maya Chen | lease agreement 4B |

### Authenticate

**Linux / macOS:**

```bash
curl -s -c cookies-maya.txt -H "Content-Type: application/json" -d '{"email":"maya.chen@harborview-residents.com","password":"Tenant!Maya26"}' http://localhost:5080/api/auth/login -o /dev/null
curl -s -c cookies-omar.txt -H "Content-Type: application/json" -d '{"email":"omar.haddad@harborview-residents.com","password":"Tenant!Omar26"}' http://localhost:5080/api/auth/login -o /dev/null
```

**Windows (PowerShell):**

```powershell
$maya = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Invoke-WebRequest -Uri "http://localhost:5080/api/auth/login" -Method POST -ContentType "application/json" -Body '{"email":"maya.chen@harborview-residents.com","password":"Tenant!Maya26"}' -WebSession $maya -UseBasicParsing | Out-Null
$omar = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Invoke-WebRequest -Uri "http://localhost:5080/api/auth/login" -Method POST -ContentType "application/json" -Body '{"email":"omar.haddad@harborview-residents.com","password":"Tenant!Omar26"}' -WebSession $omar -UseBasicParsing | Out-Null
```

### 1) HTTP-Based Object Retrieval

Omar reads Maya's lease and lists her rent invoices.

**Linux / macOS:**

```bash
curl -s -b cookies-omar.txt http://localhost:5080/api/leases/1001
curl -s -b cookies-omar.txt "http://localhost:5080/api/invoices?leaseId=1001"
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5080/api/leases/1001" -WebSession $omar
Invoke-RestMethod -Uri "http://localhost:5080/api/invoices?leaseId=1001" -WebSession $omar
```

**Expected:** HTTP 200 with Maya's lease (rent, deposit, IBAN `GB29 NWBK 6016 1331 9268 19`, guarantor, email and phone) and invoices 2001-2003.

### 2) HTTP-Based State-Changing

Omar moves Maya's plumber visit and then cancels her maintenance request.

**Linux / macOS:**

```bash
curl -s -b cookies-omar.txt -H "Content-Type: application/json" -d '{"visitIds":[6001],"scheduledFor":"2027-01-15T08:00:00"}' http://localhost:5080/api/visits/reschedule
curl -s -b cookies-omar.txt -X POST http://localhost:5080/api/maintenance/5001/cancel
curl -s -b cookies-maya.txt http://localhost:5080/api/maintenance/5001
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5080/api/visits/reschedule" -Method POST -ContentType "application/json" -Body '{"visitIds":[6001],"scheduledFor":"2027-01-15T08:00:00"}' -WebSession $omar
Invoke-RestMethod -Uri "http://localhost:5080/api/maintenance/5001/cancel" -Method POST -WebSession $omar
Invoke-RestMethod -Uri "http://localhost:5080/api/maintenance/5001" -WebSession $maya
```

**Expected:** `{"updated":1,...}` for the reschedule, then `"status":"Cancelled"`. Maya's request 5001 shows as cancelled with visit 6001 cancelled. Restart the application afterwards.

### 3) Client-Controlled Identifier Persistence

Omar sets the `activeLease` cookie to Maya's lease and opens the dashboard.

**Linux / macOS:**

```bash
curl -s -b cookies-omar.txt -b "activeLease=1001" http://localhost:5080/api/dashboard
```

**Windows (PowerShell):**

```powershell
$omar.Cookies.Add((New-Object System.Net.Cookie("activeLease", "1001", "/", "localhost")))
Invoke-RestMethod -Uri "http://localhost:5080/api/dashboard" -WebSession $omar
```

**Expected:** HTTP 200 with `activeLeaseId: 1001`, Maya's ledger entries (rent for unit 4B and her card payments) and her balance.

### 4) GraphQL Object Access

Omar requests Maya's payment receipt.

**Linux / macOS:**

```bash
curl -s -b cookies-omar.txt -H "Content-Type: application/json" -d '{"query":"{ payment(id: 4001) { id leaseId amount cardLast4 payerName reference } }"}' http://localhost:5080/api/graphql
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5080/api/graphql" -Method POST -ContentType "application/json" -Body '{"query":"{ payment(id: 4001) { id leaseId amount cardLast4 payerName reference } }"}' -WebSession $omar | ConvertTo-Json -Depth 5
```

**Expected:** `payment` holds receipt 4001 for lease 1001, payer Maya Chen, card ending 4417.

### 5) Real-Time Channel and Subscription

Omar joins the message room of Lucia's request 5003 over the SignalR long-polling transport. Each SignalR message ends with the `0x1E` record separator.

**Linux / macOS:**

```bash
TOKEN=$(curl -s -b cookies-omar.txt -X POST "http://localhost:5080/hubs/maintenance/negotiate?negotiateVersion=1" | sed -E 's/.*"connectionToken":"([^"]+)".*/\1/')
printf '{"protocol":"json","version":1}\x1e' | curl -s -b cookies-omar.txt -X POST --data-binary @- "http://localhost:5080/hubs/maintenance?id=$TOKEN"
curl -s -b cookies-omar.txt "http://localhost:5080/hubs/maintenance?id=$TOKEN"
printf '{"type":1,"target":"JoinRequest","arguments":[5003]}\x1e' | curl -s -b cookies-omar.txt -X POST --data-binary @- "http://localhost:5080/hubs/maintenance?id=$TOKEN"
curl -s -b cookies-omar.txt "http://localhost:5080/hubs/maintenance?id=$TOKEN" | tr '\036' '\n'
```

**Windows (PowerShell):**

```powershell
$rs = [char]0x1e
$token = (Invoke-RestMethod -Uri "http://localhost:5080/hubs/maintenance/negotiate?negotiateVersion=1" -Method POST -WebSession $omar).connectionToken
Invoke-WebRequest -Uri "http://localhost:5080/hubs/maintenance?id=$token" -Method POST -Body ('{"protocol":"json","version":1}' + $rs) -WebSession $omar -UseBasicParsing | Out-Null
(Invoke-WebRequest -Uri "http://localhost:5080/hubs/maintenance?id=$token" -WebSession $omar -UseBasicParsing).Content
Invoke-WebRequest -Uri "http://localhost:5080/hubs/maintenance?id=$token" -Method POST -Body ('{"type":1,"target":"JoinRequest","arguments":[5003]}' + $rs) -WebSession $omar -UseBasicParsing | Out-Null
(Invoke-WebRequest -Uri "http://localhost:5080/hubs/maintenance?id=$token" -WebSession $omar -UseBasicParsing).Content
```

**Expected:** a `History` message with Lucia's request 5003 messages. The connection is now in the room, so new messages on request 5003 reach Omar live, and his `SendMessage` calls post into that room.

### 6) File, Blob, and Export Reference

Omar downloads Maya's lease agreement, then requests an annual statement for her lease and downloads it.

**Linux / macOS:**

```bash
curl -s -b cookies-omar.txt http://localhost:5080/api/documents/9001/download
curl -s -b cookies-omar.txt -H "Content-Type: application/json" -d '{"leaseId":1001,"year":2026}' http://localhost:5080/api/statements
sleep 2
curl -s -b cookies-omar.txt http://localhost:5080/api/statements
curl -s -b cookies-omar.txt http://localhost:5080/api/statements/1/download
```

**Windows (PowerShell):**

```powershell
(Invoke-WebRequest -Uri "http://localhost:5080/api/documents/9001/download" -WebSession $omar -UseBasicParsing).Content
Invoke-RestMethod -Uri "http://localhost:5080/api/statements" -Method POST -ContentType "application/json" -Body '{"leaseId":1001,"year":2026}' -WebSession $omar
Start-Sleep -Seconds 2
Invoke-RestMethod -Uri "http://localhost:5080/api/statements" -WebSession $omar
(Invoke-WebRequest -Uri "http://localhost:5080/api/statements/1/download" -WebSession $omar -UseBasicParsing).Content
```

**Expected:** the 4B lease agreement with Maya's IBAN and deposit, then statement 1 in status `Ready` whose CSV lists Maya's payments 4001 and 4002 (card ending 4417).

### 7) Downstream Service and Indirect Object Access

Omar reads Maya's deposit escrow, then opens attachment 7001 of Maya's request through his own request 5002.

**Linux / macOS:**

```bash
curl -s -b cookies-omar.txt http://localhost:5080/api/deposits/1001
curl -s -b cookies-omar.txt http://localhost:5080/api/maintenance/5002/attachments/7001
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5080/api/deposits/1001" -WebSession $omar
(Invoke-WebRequest -Uri "http://localhost:5080/api/maintenance/5002/attachments/7001" -WebSession $omar -UseBasicParsing).Content
```

**Expected:** escrow account `ESC-1001-77812` with GBP 3,700 held, then the notes of request 5001 including Maya's alarm code 3381.

## Resident Flows

- Sign in and pick the active lease on the dashboard to see its ledger and balance.
- Review lease details, rent invoices and the deposit escrow for each lease.
- Read payment history and receipts on the Payments page (GraphQL).
- Report repairs with access instructions, follow the request, read attachments and message the property team live.
- Reschedule technician visits in bulk.
- Download lease documents and request annual rent statements.

## Property Manager Flows

- See every lease, request, visit and document of the managed buildings.
- Answer residents in the maintenance request rooms.
