# Payment Gateway API

A simple payment processing system built with .NET. This API lets merchants accept card payments online by connecting to a bank.

## What can this API do?
The API has two main jobs:

### 1. Process a Payment
When a merchant wants to charge a customer's card, they send a request to the API. The API will:
- Check that all the card details are correct 
- Send the payment to the bank
- Tell the merchant if the payment was approved, declined, or rejected

### 2. Look Up a Payment
A merchant can ask "what happened with payment #123?" and get back all the details they need.

## Quick Start

**Prerequisites:** .NET SDK 10.0+ and Docker

1. **Start the bank simulator:**
   ```bash
   docker-compose up
   ```
   Keep this terminal open. The simulator runs at `http://localhost:8080`.

2. **Start the API** (in a new terminal):
   ```bash
   dotnet run --project src/PaymentGateway.Api/PaymentGateway.Api.csproj
   ```
   API will be available at:
   - `https://localhost:8081/swagger` (Swagger UI)

3. **Test it:** Open Swagger UI and try `POST /api/Payments` with:
   - Header: `Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000`
   - Body:
     ```json
     {
       "cardNumber": 1234567890123451,
       "expiryMonth": 12,
       "expiryYear": 2025,
       "currency": "GBP",
       "amount": 1000,
       "cvv": 123
     }
     ```
   Cards ending in odd numbers are authorized; even numbers are declined.

4. **Run tests:**
   ```bash
   dotnet test
   ```

### Looking Up a Payment

To see what happened with a payment, you need:
- **Where**: `GET https://localhost:8081/api/Payments/[payment-id]`
- Just send a GET request with the payment ID you got earlier

**Example:**
```bash
GET https://localhost:8081/api/Payments/550e8400-e29b-41d4-a716-446655440000
```
You'll get back the same payment information as when you created it.

### Important Rules:

**What Gets Stored:**
- Only payments that reach the bank (Authorized or Declined) are saved
- Rejected payments are NOT saved (because we never asked the bank)

**Security:**
- The card full number is never stored or sent back to the user (only the last 4 digits)

## Project Structure

```
src/PaymentGateway.Api/
├── Controllers/
│   └── PaymentsController.cs          ← Handles incoming requests
├── Services/
│   ├── PaymentValidationService.cs    ← Checks if card details are valid
│   ├── BankService.cs                 ← Talks to the bank simulator
│   └── PaymentsRepository.cs          ← Stores payments in memory
├── Models/
│   ├── Requests/
│   │   └── PostPaymentRequest.cs      ← What the user sends
│   └── Responses/
│       ├── PostPaymentResponse.cs     ← What is sent to the back when creating
│       └── GetPaymentResponse.cs      ← What is sent back when looking up
└── Enums/
    ├── PaymentStatus.cs               ← Authorized, Declined, Rejected
    └── ErrorActivity.cs               ← Error messages
```

## Troubleshooting

- **"Cannot connect to bank simulator"** → Ensure `docker-compose up` is running
- **"Payment always gets Rejected"** → Verify card number (14-19 digits), future expiry date, and currency (GBP/USD/EUR)
- **Tests fail** → Ensure .NET SDK 10.0+ is installed and run `dotnet restore`

## Future Considerations
- **Makefile**: Add a Makefile to run all commands at once (build, test, run, docker-compose)
- **Database Persistence**: Replace in-memory storage with a persistent database (PostgreSQL or SQL Server) for data durability and scalability
- **Integration Tests**: Add comprehensive integration tests 
- **Security Testing**: Include security scanning and penetration testing

