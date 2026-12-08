# Financial Transaction Service — API Reference

Protected endpoints require an `Authorization: Bearer <token>` header with the corresponding user, administrator, or ATM role.

### Money operation requests

Deposits, withdrawals, transfers, and administrator balance adjustments require an `Idempotency-Key` header containing a UUID. Generate a new key for each operation and reuse it with the same request if you lose the response. A completed operation returns `204` on replay. Reusing its key with different operation details returns `409`.

The absolute amount must be between 0.01 and 5,000,000 with at most two decimal places of precision. Each new ledger entry exposes the shared `operationId`. Entries written before the upgrade have a null `operationId`.

---

## Authentication

Authentication and credential changes are limited to 90 requests per minute per source IP. PIN authentication and changes additionally share a limit of five attempts per account over 15 minutes. The limits apply per running application instance.

### POST /api/auth/user/atm

Authenticate via PIN (ATM flow). Returns a signed JWT.

**Request:**

```http
POST /api/auth/user/atm
Content-Type: application/json

{
  "accountId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "pin": "1234"
}
```

**Response 200:**

```text
"eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

**Response 401:**

```text
"Incorrect pin code"
```

---

### POST /api/auth/user/online

Authenticate via password (online banking flow). Returns a signed JWT.

**Request:**

```http
POST /api/auth/user/online
Content-Type: application/json
{
  "accountId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "password": "MySecurePass123"
}
```

**Response 200:**

```text
"eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

**Response 401:**

```text
"Incorrect password"
```

---

### POST /api/auth/admin

Authenticate as administrator. Returns a signed admin JWT.

**Request:**

```http
POST /api/auth/admin
Content-Type: application/json
{
  "password": "<configured admin password>"
}
```

**Response 200:**

```text
"eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

**Response 401:**

```text
"Invalid admin password"
```

---

### POST /api/auth/atm

A trusted ATM client sends its configured ATM password to obtain a bearer token for deposit confirmations.

```http
POST /api/auth/atm
Content-Type: application/json

{
  "password": "<configured ATM password>"
}
```

---

## Account (User)

User routes require `Authorization: Bearer <user-token>`. Registration is public. ATM deposit confirmations require an ATM token.

### POST /api/accounts/register

Submit a four-digit `pin` and a `password` to register an account. The response includes its `id`.

### GET /api/accounts/balance

Returns the current balance of the authenticated account.

**Request:**

```http
GET /api/accounts/balance
Authorization: Bearer <token>
```

**Response 200:**

```json
{
  "balance": 1500.00
}
```

**Response 404:**

```text
"Account with ID:3fa85f64-5717-4562-b3fc-2c963f66afa6 not found"
```

---

### GET /api/accounts/transactions

Returns a page of transaction history sorted by timestamp and ID, newest first. The optional `from` and `to` bounds are inclusive. `limit` defaults to 50 and accepts values from 1 to 100. For the next page, send `nextCursor.timestamp` as `beforeTimestamp` and `nextCursor.id` as `beforeId`, using the same date range. A null `nextCursor` indicates the final page.

**Request:**

```http
GET /api/accounts/transactions?from=2024-01-01T00:00:00Z&to=2024-12-31T23:59:59Z
Authorization: Bearer <token>
```

**Response 200:**

```json
{
  "transactions": [
    {
      "id": "3ac8e239-8370-4503-9063-d2efcab8cd19",
      "operationId": "92f9ccc4-761c-4bcb-9829-1443049703bd",
      "type": "Withdraw",
      "amount": 250.00,
      "timestamp": "2024-06-16T14:00:00+00:00"
    },
    {
      "id": "d76da216-3780-440d-9d40-f49a02ad2cf7",
      "operationId": null,
      "type": "Deposit",
      "amount": 1000.00,
      "timestamp": "2024-06-15T10:30:00+00:00"
    }
  ],
  "nextCursor": null
}
```

**Response 404:**

```text
"Account with ID:3fa85f64-5717-4562-b3fc-2c963f66afa6 not found"
```

---

### POST /api/accounts/deposit/atm

A trusted ATM confirms funds received for the specified account. Use the device's stable confirmation UUID as the idempotency key.

**Request:**

```http
POST /api/accounts/deposit/atm
Authorization: Bearer <atm-token>
Idempotency-Key: 38932e56-5ce6-4edb-9a42-53b8d522bc82
Content-Type: application/json
{
  "accountId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 500.00
}
```

**Response 204:** No content

**Response 403:**

```text
"Account is locked"
```

**Response 400:**

```text
"The operation amount must be between 0.01 and 5000000"
```

---

### POST /api/accounts/withdraw/atm

Withdraw money from the authenticated account.

**Request:**

```http
POST /api/accounts/withdraw/atm
Authorization: Bearer <token>
Idempotency-Key: 92f9ccc4-761c-4bcb-9829-1443049703bd
Content-Type: application/json
{
  "amount": 200.00
}
```

**Response 204:** No content

**Response 403:**

```text
"Insufficient funds"
```

**Response 403:**

```text
"Account is locked"
```

---

### POST /api/accounts/transfer

Transfer money to another account.

**Request:**

```http
POST /api/accounts/transfer
Authorization: Bearer <token>
Idempotency-Key: 6fe31a78-b5bc-477d-a793-a2e3aab61722
Content-Type: application/json
{
  "receiverId": "9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d",
  "amount": {
    "amount": 300.00
  }
}
```

**Response 204:** No content

**Response 404:**

```text
"Account with ID:9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d not found"
```

**Response 403:**

```text
"Insufficient funds"
```

---

### PUT /api/accounts/pin

Set the initial PIN or change an existing PIN by providing `currentPin`.

**Request:**

```http
PUT /api/accounts/pin
Authorization: Bearer <token>
Content-Type: application/json
{
  "pin": "5678",
  "currentPin": "1234"
}
```

**Response 204:** No content

**Response 400:**

```text
"Invalid pin code format"
```

---

### PUT /api/accounts/password/set

Set the first password for the authenticated account. If an account already has a password, this endpoint returns `409` and the caller must use the password change endpoint.

**Request:**

```http
PUT /api/accounts/password/set
Authorization: Bearer <token>
Content-Type: application/json
{
  "password": "NewPassword123"
}
```

**Response 204:** No content

---

### PUT /api/accounts/password/change

Change password by providing the current password.

**Request:**

```http
PUT /api/accounts/password/change
Authorization: Bearer <token>
Content-Type: application/json
{
  "oldPassword": "OldPassword123",
  "newPassword": "NewPassword456"
}
```

**Response 204:** No content

**Response 401:**

```text
"Incorrect password"
```

---

## Admin

> All endpoints require `Authorization: Bearer <admin-token>`

### POST /api/admin/accounts

Create a new bank account. PIN and password are auto-generated server-side.

**Request:**

```http
POST /api/admin/accounts
Authorization: Bearer <admin-token>
```

**Response 200:**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

---

### POST /api/admin/accounts/{id}/lock

Lock an account, preventing all deposits and withdrawals.

**Request:**

```http
POST /api/admin/accounts/3fa85f64-5717-4562-b3fc-2c963f66afa6/lock
Authorization: Bearer <admin-token>
```

**Response 204:** No content

**Response 404:**

```text
"Account with ID:3fa85f64-5717-4562-b3fc-2c963f66afa6 not found"
```

---

### POST /api/admin/accounts/{id}/unlock

Unlock a previously locked account.

**Request:**

```http
POST /api/admin/accounts/3fa85f64-5717-4562-b3fc-2c963f66afa6/unlock
Authorization: Bearer <admin-token>
```

**Response 204:** No content

**Response 404:**

```text
"Account with ID:3fa85f64-5717-4562-b3fc-2c963f66afa6 not found"
```

---

### DELETE /api/admin/accounts/{id}

Soft-delete an account. Hidden from all queries but retained in the database.

**Request:**

```http
DELETE /api/admin/accounts/3fa85f64-5717-4562-b3fc-2c963f66afa6
Authorization: Bearer <admin-token>
```

**Response 204:** No content

**Response 404:**

```text
"Account with ID:3fa85f64-5717-4562-b3fc-2c963f66afa6 not found"
```

---

### PUT /api/admin/accounts/{id}/balance

Adjust account balance. Positive = deposit, negative = withdrawal.

**Request:**

```http
PUT /api/admin/accounts/3fa85f64-5717-4562-b3fc-2c963f66afa6/balance
Authorization: Bearer <admin-token>
Idempotency-Key: 258979ce-85e7-4234-90ae-96413aca813d
Content-Type: application/json

{
  "amount": -200.00
}
```

**Response 204:** No content

**Response 403:**

```text
"Insufficient funds"
```

**Response 404:**

```text
"Account with ID:3fa85f64-5717-4562-b3fc-2c963f66afa6 not found"
```

---

### GET /api/admin/accounts/{id}/transactions

View a page of transaction history for any account. This endpoint uses the same date bounds, limit, and cursor as the user endpoint.

**Request:**

```http
GET /api/admin/accounts/3fa85f64-5717-4562-b3fc-2c963f66afa6/transactions?from=2024-01-01T00:00:00Z&to=2024-12-31T23:59:59Z
Authorization: Bearer <admin-token>
```

**Response 200:**

```json
{
  "transactions": [
    {
      "type": "Deposit",
      "amount": 1000.00,
      "timestamp": "2024-06-15T10:30:00+00:00",
      "id": "d76da216-3780-440d-9d40-f49a02ad2cf7",
      "operationId": null
    }
  ],
  "nextCursor": null
}
```

**Response 404:**

```text
"Account with ID:3fa85f64-5717-4562-b3fc-2c963f66afa6 not found"
```

---

## Health Check

### GET /health

No authentication required.

**Request:**

```http
GET /health
```

**Response 200:**

```text
OK
```

---

## Error Reference

| Status | Meaning                                          |
|--------|--------------------------------------------------|
| 200    | OK — request succeeded, body contains result     |
| 204    | No Content — request succeeded, no body          |
| 400    | Bad Request — invalid input                      |
| 401    | Unauthorized — wrong password or PIN             |
| 403    | Forbidden — account locked or insufficient funds |
| 404    | Not Found — account does not exist               |
| 409    | Conflict — reused key, concurrent update, or password already set |
| 429    | Too Many Requests — credential limit exceeded  |
| 500    | Internal Server Error                            |

## Configuration and upgrade

Use the variable names in `.env.example` to prepare `.env.production`. Use a PostgreSQL connection string in Npgsql's `Host=…;Database=…;Username=…;Password=…` format. Generate a new JWT signing secret of at least 32 bytes and separate administrator and ATM passwords of at least 16 characters each. Generate the 32-byte `Security__PinHashKey` once with `openssl rand -base64 32` and retain it with the deployment secrets. Existing JWTs signed with the former key become invalid when the signing key changes.

The release maps HTTP to the host loopback interface. Route remote traffic through an HTTPS reverse proxy. Apply the EF Core migration bundle from the release image before starting the web service. The bundle uses `ConnectionStrings__DefaultConnection` and converts legacy PINs using `Security__PinHashKey`. The conversion can be rerun and processes only legacy PINs.

```sh
docker compose --env-file .env.production run --rm --no-deps --entrypoint /app/efbundle finservice
docker compose --env-file .env.production up -d --wait
```

For an existing deployment, back up PostgreSQL and stop the application during the upgrade. Reconcile any existing discrepancy between the stored balance and the signed sum of that account's ledger entries. Once PINs are hashed or the new version posts operations, recover the pre-upgrade state from the backup and reconcile subsequent ledger activity if rollback is necessary.

Run the k6 smoke test against an isolated test instance. Set `BASE_URL` and `ATM_PASSWORD` in its environment and run `SMOKE=1 k6 run k6-tests/full-api-test.js`. Omit `SMOKE` to run the staged load test.
